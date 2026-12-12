using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Common;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Time;

namespace StudentFeeLedger.Api.Services;

public class CollectionService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public CollectionService(AppDbContext db, ICacheService cache, CacheKeys keys)
    {
        _db = db;
        _cache = cache;
        _keys = keys;
    }

    public async Task<CollectionReportView> GetDailyAsync(Guid branchId, string? dateText, CancellationToken ct = default)
    {
        var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == branchId, ct);
        if (branch is null)
        {
            throw ApiException.NotFound("BRANCH_NOT_FOUND", "Branch পাওয়া যায়নি।");
        }

        var day = DhakaTime.TodayDhaka();
        if (!string.IsNullOrWhiteSpace(dateText))
        {
            if (!DhakaTime.TryParseDate(dateText, out day))
            {
                throw ApiException.BadRequest("INVALID_DATE", "তারিখ সঠিক নয়।",
                    new[] { "তারিখ YYYY-MM-DD ফরম্যাটে দিন, যেমন 2026-12-07।" });
            }
        }

        var dateKey = day.ToString("yyyy-MM-dd");
        var cacheKey = _keys.Collection(branchId, dateKey);
        var cached = await _cache.GetAsync<CollectionReportView>(cacheKey);
        if (cached is not null) return cached;

        var start = DhakaTime.StartOfDayUtc(day);
        var end = DhakaTime.EndOfDayUtc(day);

        var payments = await _db.Payments.AsNoTracking()
            .Include(p => p.Student)
            .Include(p => p.Branch)
            .Include(p => p.Reversals)
            .Where(p => p.BranchId == branchId && p.ReceivedAt >= start && p.ReceivedAt < end)
            .OrderBy(p => p.ReceivedAt)
            .ToListAsync(ct);

        var reversals = await _db.Reversals.AsNoTracking()
            .Include(r => r.Payment!).ThenInclude(p => p.Student)
            .Include(r => r.Branch)
            .Where(r => r.BranchId == branchId && r.ReversedAt >= start && r.ReversedAt < end)
            .OrderBy(r => r.ReversedAt)
            .ToListAsync(ct);

        var gross = payments.Sum(p => p.Amount);
        var reversed = reversals.Sum(r => r.Amount);

        var paymentViews = payments.Select(p =>
        {
            var reversal = p.Reversals.OrderBy(r => r.ReversedAt).FirstOrDefault();
            return new PaymentView(
                p.Id,
                p.ReceiptNumber,
                p.ReceiptNumber.ToString("D10"),
                p.StudentId,
                p.Student?.Name ?? string.Empty,
                p.BranchId,
                p.Branch?.Name ?? string.Empty,
                p.Amount,
                p.ReceivedAt,
                reversal is not null,
                reversal?.Id,
                reversal?.Reason,
                reversal?.ReversedAt);
        }).ToList();

        var reversalViews = reversals.Select(r => new ReversalView(
            r.Id,
            r.PaymentId,
            r.Payment?.ReceiptNumber ?? 0,
            (r.Payment?.ReceiptNumber ?? 0).ToString("D10"),
            r.Amount,
            r.Reason,
            r.ReversedAt,
            r.BranchId,
            r.Branch?.Name ?? string.Empty,
            r.Payment?.Student?.Name ?? string.Empty)).ToList();

        var report = new CollectionReportView(
            branchId,
            branch.Name,
            dateKey,
            gross,
            reversed,
            gross - reversed,
            payments.Count,
            reversals.Count,
            paymentViews,
            reversalViews);

        await _cache.SetAsync(cacheKey, report, CacheTtl);
        return report;
    }

    /// <summary>Bonus report: total due of every student enrolled at a branch, grouped by program.</summary>
    public async Task<DueReportView> GetDueReportAsync(Guid branchId, CancellationToken ct = default)
    {
        var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == branchId, ct);
        if (branch is null)
        {
            throw ApiException.NotFound("BRANCH_NOT_FOUND", "Branch পাওয়া যায়নি।");
        }

        var cacheKey = _keys.DueReport(branchId);
        var cached = await _cache.GetAsync<DueReportView>(cacheKey);
        if (cached is not null) return cached;

        var rows = await _db.Students.AsNoTracking()
            .Where(s => s.BranchId == branchId)
            .Select(s => new
            {
                s.Id,
                s.ProgramId,
                ProgramName = s.Program!.Name,
                s.TotalPayable,
                TotalPaid = s.Payments.Where(p => !p.Reversals.Any()).Sum(p => (long?)p.Amount) ?? 0L
            })
            .ToListAsync(ct);

        var programGroups = rows
            .GroupBy(r => new { r.ProgramId, r.ProgramName })
            .Select(g => new ProgramDueView(
                g.Key.ProgramId,
                g.Key.ProgramName,
                g.Count(),
                g.Sum(x => x.TotalPayable),
                g.Sum(x => x.TotalPaid),
                g.Sum(x => x.TotalPayable - x.TotalPaid)))
            .OrderBy(p => p.ProgramName)
            .ToList();

        var report = new DueReportView(
            branchId,
            branch.Name,
            rows.Count,
            rows.Sum(r => r.TotalPayable),
            rows.Sum(r => r.TotalPaid),
            rows.Sum(r => r.TotalPayable - r.TotalPaid),
            programGroups);

        await _cache.SetAsync(cacheKey, report, CacheTtl);
        return report;
    }
}
