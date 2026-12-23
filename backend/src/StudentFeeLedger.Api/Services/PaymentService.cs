using System.Data;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Common;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public class PaymentService
{
    /// <summary>Small tolerance so that slightly skewed clocks between app instances do not fail.</summary>
    public const int MaxClockSkewSeconds = 60;

    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(AppDbContext db, ICacheService cache, CacheKeys keys, ILogger<PaymentService> logger)
    {
        _db = db;
        _cache = cache;
        _keys = keys;
        _logger = logger;
    }

    /// <summary>
    /// Takes money from a student.
    /// Rules enforced here: the amount can never exceed the due, the receipt number is gap free,
    /// and a retried request (same idempotency key) never books the money twice.
    /// </summary>
    public async Task<PaymentResult> CreateAsync(
        Guid studentId,
        CreatePaymentRequest request,
        string? idempotencyKey,
        CancellationToken ct = default)
    {
        if (request.Amount <= 0)
        {
            throw ApiException.BadRequest("INVALID_AMOUNT", "টাকার পরিমাণ ১ টাকার বেশি হতে হবে।",
                new[] { "শূন্য বা ঋণাত্মক টাকা নেওয়া যাবে না।" });
        }

        var key = NormalizeKey(idempotencyKey);

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

        // 1) Lock the student. Everything else on this student waits here, which is what keeps
        //    concurrent cashiers from both seeing the same due and both taking the money.
        if (!await _db.LockAsync("students", "id", studentId, ct))
        {
            await tx.RollbackAsync(ct);
            throw ApiException.NotFound("STUDENT_NOT_FOUND", "শিক্ষার্থী পাওয়া যায়নি।");
        }

        // 2) Same request sent twice (double click / retry) must not book the money twice.
        if (key is not null)
        {
            var replay = await _db.Payments.AsNoTracking()
                .Include(p => p.Branch)
                .Include(p => p.Student)
                .Include(p => p.Reversals)
                .FirstOrDefaultAsync(p => p.StudentId == studentId && p.IdempotencyKey == key, ct);

            if (replay is not null)
            {
                await tx.RollbackAsync(ct);
                _logger.LogInformation("Idempotent payment replay for student {StudentId}", studentId);
                var replayedView = ToPaymentView(replay, replay.Student?.Name ?? string.Empty, replay.Branch?.Name ?? string.Empty);
                return new PaymentResult(replayedView, Replayed: true);
            }
        }

        // 3) The branch must exist and must be locked before a receipt number is handed out.
        if (!await _db.LockAsync("branches", "id", request.BranchId, ct))
        {
            await tx.RollbackAsync(ct);
            throw ApiException.NotFound("BRANCH_NOT_FOUND", "Branch পাওয়া যায়নি। উপরের dropdown থেকে branch বেছে নিন।");
        }

        var student = await _db.Students.AsNoTracking().FirstAsync(s => s.Id == studentId, ct);
        var branch = await _db.Branches.FirstAsync(b => b.Id == request.BranchId, ct);

        // 4) Due is computed while the student row is locked, so it always includes every
        //    payment that is already committed.
        var paid = await _db.Payments.AsNoTracking()
            .Where(p => p.StudentId == studentId && !p.Reversals.Any())
            .SumAsync(p => (long?)p.Amount, ct) ?? 0L;

        var due = student.TotalPayable - paid;

        if (due <= 0)
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Unprocessable("NO_DUE", "এই শিক্ষার্থীর কোনো বাকি টাকা নেই।");
        }

        if (request.Amount > due)
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Unprocessable(
                "AMOUNT_EXCEEDS_DUE",
                $"বাকি টাকা {due} টাকা, তার বেশি টাকা নেওয়া যাবে না।");
        }

        // 5) The payment time may be back dated but never in the future.
        var receivedAt = request.ReceivedAt?.ToUniversalTime() ?? DateTimeOffset.UtcNow;
        if (receivedAt > DateTimeOffset.UtcNow.AddSeconds(MaxClockSkewSeconds))
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Unprocessable("FUTURE_DATE", "ভবিষ্যতের সময়ে টাকা নেওয়া যাবে না।");
        }

        // 6) Gap free receipt number: the branch row is locked, so two cashiers at the same
        //    counter can never receive the same number and no number is skipped.
        var nextSequence = branch.NextReceiptSeq + 1;
        if (nextSequence > ReceiptNumber.MaxSequence)
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Unprocessable("RECEIPT_EXHAUSTED", "এই branch-এর receipt নম্বর শেষ।");
        }

        branch.NextReceiptSeq = nextSequence;

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            BranchId = branch.Id,
            ReceiptNumber = ReceiptNumber.Build(branch.Code, nextSequence),
            Amount = request.Amount,
            ReceivedAt = receivedAt,
            IdempotencyKey = key,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.Payments.Add(payment);

        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            _db.ChangeTracker.Clear();
            throw ApiException.Conflict("PAYMENT_CONFLICT", "টাকা গ্রহণ করা যায়নি। একই কাজটি আবার চেষ্টা করুন।");
        }

        await InvalidateAsync(payment, student.BranchId, receivedAt, ct);

        return new PaymentResult(ToPaymentView(payment, student.Name, branch.Name), Replayed: false);
    }

    /// <summary>
    /// Reverses a payment. The payment row itself is never touched - a separate audit row is
    /// written, and the unique index on payment_id makes sure it can happen only once.
    /// </summary>
    public async Task<ReversalView> ReverseAsync(
        Guid paymentId,
        CreateReversalRequest request,
        string? idempotencyKey,
        CancellationToken ct = default)
    {
        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length == 0)
        {
            throw ApiException.BadRequest("REASON_REQUIRED", "উল্টো করার কারণ লিখতে হবে।",
                new[] { "কারণ ছাড়া payment উল্টো করা যাবে না।" });
        }

        if (reason.Length > 500)
        {
            throw ApiException.BadRequest("REASON_TOO_LONG", "কারণ বেশি লম্বা।",
                new[] { "কারণ সর্বোচ্চ ৫০০ অক্ষরের।" });
        }

        var key = NormalizeKey(idempotencyKey);

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

        var payment = await _db.Payments.AsNoTracking()
            .Include(p => p.Student)
            .Include(p => p.Branch)
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);

        if (payment is null)
        {
            await tx.RollbackAsync(ct);
            throw ApiException.NotFound("PAYMENT_NOT_FOUND", "পেমেন্ট পাওয়া যায়নি।");
        }

        // Retry of the very same reversal request returns the existing record instead of failing.
        if (key is not null)
        {
            var replay = await _db.Reversals.AsNoTracking()
                .Include(r => r.Branch)
                .FirstOrDefaultAsync(r => r.PaymentId == paymentId && r.IdempotencyKey == key, ct);

            if (replay is not null)
            {
                await tx.RollbackAsync(ct);
                return ToReversalView(replay, payment.ReceiptNumber, payment.Student?.Name ?? string.Empty, payment.Branch?.Name ?? string.Empty);
            }
        }

        // Lock order: student -> payment.
        if (!await _db.LockAsync("students", "id", payment.StudentId, ct))
        {
            await tx.RollbackAsync(ct);
            throw ApiException.NotFound("STUDENT_NOT_FOUND", "শিক্ষার্থী পাওয়া যায়নি।");
        }

        if (!await _db.LockAsync("payments", "id", paymentId, ct))
        {
            await tx.RollbackAsync(ct);
            throw ApiException.NotFound("PAYMENT_NOT_FOUND", "পেমেন্ট পাওয়া যায়নি।");
        }

        var alreadyReversed = await _db.Reversals.AsNoTracking().AnyAsync(r => r.PaymentId == paymentId, ct);
        if (alreadyReversed)
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Conflict("ALREADY_REVERSED", "এই payment ইতিমধ্যে উল্টো করা হয়েছে।");
        }

        var reversedAt = request.ReversedAt?.ToUniversalTime() ?? DateTimeOffset.UtcNow;
        if (reversedAt > DateTimeOffset.UtcNow.AddSeconds(MaxClockSkewSeconds))
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Unprocessable("FUTURE_DATE", "ভবিষ্যতের সময়ে উল্টো করা যাবে না।");
        }

        if (reversedAt < payment.ReceivedAt)
        {
            await tx.RollbackAsync(ct);
            throw ApiException.Unprocessable("INVALID_DATE", "উল্টো করার সময় payment-এর সময়ের পরে হতে হবে।");
        }

        var reversal = new PaymentReversal
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            BranchId = payment.BranchId,
            Amount = payment.Amount,
            Reason = reason,
            ReversedAt = reversedAt,
            IdempotencyKey = key,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.Reversals.Add(reversal);

        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            _db.ChangeTracker.Clear();
            throw ApiException.Conflict("ALREADY_REVERSED", "এই payment ইতিমধ্যে উল্টো করা হয়েছে।");
        }

        await _cache.RemoveAsync(_keys.Collection(payment.BranchId, ToDhakaDate(reversedAt)));
        await _cache.RemoveAsync(_keys.DueReport(payment.Student?.BranchId ?? Guid.Empty));
        await _cache.RemoveAsync(_keys.Branches);

        return ToReversalView(reversal, payment.ReceiptNumber, payment.Student?.Name ?? string.Empty, payment.Branch?.Name ?? string.Empty);
    }

    private async Task InvalidateAsync(Payment payment, Guid studentBranchId, DateTimeOffset receivedAt, CancellationToken ct)
    {
        await _cache.RemoveAsync(_keys.Collection(payment.BranchId, ToDhakaDate(receivedAt)));
        await _cache.RemoveAsync(_keys.DueReport(studentBranchId));

        // The branch list carries the receipt counter, so it must not stay stale after a payment.
        await _cache.RemoveAsync(_keys.Branches);
    }

    private static string ToDhakaDate(DateTimeOffset instant) =>
        Time.DhakaTime.ToDhaka(instant).ToString("yyyy-MM-dd");

    private static string? NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        var trimmed = key.Trim();
        return trimmed.Length > 100 ? trimmed[..100] : trimmed;
    }

    /// <summary>The booked payment plus a flag that marks an idempotent replay.</summary>
    public record PaymentResult(PaymentView View, bool Replayed);

    public static PaymentView ToPaymentView(Payment payment, string studentName, string branchName)
    {
        var reversal = payment.Reversals.OrderBy(r => r.ReversedAt).FirstOrDefault();
        return new PaymentView(
            payment.Id,
            payment.ReceiptNumber,
            ReceiptNumber.Format(payment.ReceiptNumber),
            payment.StudentId,
            studentName,
            payment.BranchId,
            branchName,
            payment.Amount,
            payment.ReceivedAt,
            reversal is not null,
            reversal?.Id,
            reversal?.Reason,
            reversal?.ReversedAt);
    }

    public static ReversalView ToReversalView(PaymentReversal reversal, long receiptNumber, string studentName, string branchName) =>
        new(
            reversal.Id,
            reversal.PaymentId,
            receiptNumber,
            ReceiptNumber.Format(receiptNumber),
            reversal.Amount,
            reversal.Reason,
            reversal.ReversedAt,
            reversal.BranchId,
            branchName,
            studentName);
}
