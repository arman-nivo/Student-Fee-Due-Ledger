using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Common;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public class StudentService
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public StudentService(AppDbContext db, ICacheService cache, CacheKeys keys)
    {
        _db = db;
        _cache = cache;
        _keys = keys;
    }

    public async Task<StudentDetailsView> EnrollAsync(CreateStudentRequest request, CancellationToken ct = default)
    {
        var name = (request.Name ?? string.Empty).Trim();
        var mobile = (request.Mobile ?? string.Empty).Trim();
        var errors = new List<string>();

        if (name.Length < 2) errors.Add("শিক্ষার্থীর নাম কমপক্ষে ২ অক্ষরের হতে হবে।");
        if (name.Length > 120) errors.Add("শিক্ষার্থীর নাম সর্বোচ্চ ১২০ অক্ষরের।");
        if (!Regex.IsMatch(mobile, "^[0-9]{11}$") || !mobile.StartsWith("01")) errors.Add("মোবাইল নম্বর ১১ ডিজিটের হতে হবে (যেমন 01712345678)।");
        if (request.CourseIds is null || request.CourseIds.Count == 0) errors.Add("অন্তত একটি course নির্বাচন করুন।");
        if (!MoneyCalculator.IsValidPercent(request.DiscountPercent))
        {
            errors.Add("Discount ০ থেকে ১০০ এর মধ্যে হতে হবে এবং সর্বোচ্চ ২ দশমিক ঘর থাকতে পারবে।");
        }

        if (errors.Count > 0)
        {
            throw ApiException.BadRequest("VALIDATION_FAILED", "কিছু তথ্য ঠিক নয়।", errors);
        }

        if (!await _db.Branches.AnyAsync(b => b.Id == request.BranchId, ct))
        {
            throw ApiException.NotFound("BRANCH_NOT_FOUND", "Branch পাওয়া যায়নি। উপরের dropdown থেকে branch বেছে নিন।");
        }

        var program = await _db.Programs.Include(p => p.Courses).FirstOrDefaultAsync(p => p.Id == request.ProgramId, ct);
        if (program is null)
        {
            throw ApiException.NotFound("PROGRAM_NOT_FOUND", "Program পাওয়া যায়নি।");
        }

        var courseIds = (request.CourseIds ?? new List<Guid>()).Distinct().ToList();
        var courses = program.Courses.Where(c => courseIds.Contains(c.Id)).OrderBy(c => c.Name).ToList();
        if (courses.Count != courseIds.Count)
        {
            throw ApiException.BadRequest("COURSE_MISMATCH", "নির্বাচিত course গুলো program-এর সাথে মিলছে না।",
                new[] { "শুধু এই program-এর course গুলোই নির্বাচন করা যাবে।" });
        }

        var fees = courses.Select(c => c.Fee).ToList();
        var totalFee = fees.Sum();
        var totalDiscount = MoneyCalculator.CalculateDiscount(totalFee, request.DiscountPercent);
        var totalPayable = totalFee - totalDiscount;
        var discounts = MoneyCalculator.AllocateDiscount(fees, request.DiscountPercent);

        var student = new Student
        {
            Id = Guid.NewGuid(),
            Name = name,
            Mobile = mobile,
            BranchId = request.BranchId,
            ProgramId = program.Id,
            DiscountPercent = request.DiscountPercent,
            TotalFee = totalFee,
            TotalDiscount = totalDiscount,
            TotalPayable = totalPayable,
            EnrolledAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        for (var i = 0; i < courses.Count; i++)
        {
            student.StudentCourses.Add(new StudentCourse
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                CourseId = courses[i].Id,
                CourseName = courses[i].Name,
                Fee = fees[i],
                Discount = discounts[i],
                Payable = fees[i] - discounts[i]
            });
        }

        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);

        await _cache.RemoveAsync(_keys.DueReport(student.BranchId));

        return await GetDetailsAsync(student.Id, ct);
    }

    public async Task<List<StudentSummaryView>> ListAsync(string? search, CancellationToken ct = default)
    {
        var query = _db.Students.AsNoTracking().AsQueryable();

        var term = (search ?? string.Empty).Trim();
        if (term.Length > 0)
        {
            var lowered = term.ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(lowered) ||
                s.Mobile.ToLower().Contains(lowered));
        }

        var rows = await query
            .OrderByDescending(s => s.EnrolledAt)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Mobile,
                s.ProgramId,
                s.BranchId,
                s.DiscountPercent,
                s.TotalFee,
                s.TotalDiscount,
                s.TotalPayable,
                s.EnrolledAt,
                ProgramName = s.Program!.Name,
                BranchName = s.Branch!.Name,
                TotalPaid = s.Payments.Where(p => !p.Reversals.Any()).Sum(p => (long?)p.Amount) ?? 0L
            })
            .ToListAsync(ct);

        return rows
            .Select(r => new StudentSummaryView(
                r.Id,
                r.Name,
                r.Mobile,
                r.ProgramName,
                r.ProgramId,
                r.BranchName,
                r.BranchId,
                r.DiscountPercent,
                r.TotalFee,
                r.TotalDiscount,
                r.TotalPayable,
                r.TotalPaid,
                r.TotalPayable - r.TotalPaid,
                r.EnrolledAt))
            .ToList();
    }

    public async Task<StudentDetailsView> GetDetailsAsync(Guid studentId, CancellationToken ct = default)
    {
        var student = await _db.Students.AsNoTracking()
            .Include(s => s.Program)
            .Include(s => s.Branch)
            .Include(s => s.StudentCourses)
            .FirstOrDefaultAsync(s => s.Id == studentId, ct);

        if (student is null)
        {
            throw ApiException.NotFound("STUDENT_NOT_FOUND", "শিক্ষার্থী পাওয়া যায়নি।");
        }

        var payments = await _db.Payments.AsNoTracking()
            .Include(p => p.Branch)
            .Include(p => p.Reversals)
            .Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.ReceivedAt)
            .ToListAsync(ct);

        var totalPaid = payments.Where(p => p.Reversals.Count == 0).Sum(p => p.Amount);

        var paymentViews = payments.Select(p =>
        {
            var reversal = p.Reversals.OrderBy(r => r.ReversedAt).FirstOrDefault();
            return new PaymentView(
                p.Id,
                p.ReceiptNumber,
                p.ReceiptNumber.ToString("D10"),
                p.StudentId,
                student.Name,
                p.BranchId,
                p.Branch?.Name ?? string.Empty,
                p.Amount,
                p.ReceivedAt,
                reversal is not null,
                reversal?.Id,
                reversal?.Reason,
                reversal?.ReversedAt);
        }).ToList();

        var courseViews = student.StudentCourses
            .OrderBy(c => c.CourseName)
            .Select(c => new StudentCourseView(c.CourseId, c.CourseName, c.Fee, c.Discount, c.Payable))
            .ToList();

        return new StudentDetailsView(
            student.Id,
            student.Name,
            student.Mobile,
            student.Program?.Name ?? string.Empty,
            student.ProgramId,
            student.Branch?.Name ?? string.Empty,
            student.BranchId,
            student.DiscountPercent,
            student.TotalFee,
            student.TotalDiscount,
            student.TotalPayable,
            totalPaid,
            student.TotalPayable - totalPaid,
            student.EnrolledAt,
            courseViews,
            paymentViews);
    }
}
