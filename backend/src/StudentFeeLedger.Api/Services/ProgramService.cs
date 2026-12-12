using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Common;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public class ProgramService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public ProgramService(AppDbContext db, ICacheService cache, CacheKeys keys)
    {
        _db = db;
        _cache = cache;
        _keys = keys;
    }

    public async Task<List<ProgramView>> GetAllAsync(CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<List<ProgramView>>(_keys.Programs);
        if (cached is not null) return cached;

        var programs = await _db.Programs.AsNoTracking()
            .Include(p => p.Courses.OrderBy(c => c.Name))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        var views = programs.Select(ToView).ToList();
        await _cache.SetAsync(_keys.Programs, views, CacheTtl);
        return views;
    }

    public async Task<ProgramView> CreateAsync(CreateProgramRequest request, CancellationToken ct = default)
    {
        var name = (request.Name ?? string.Empty).Trim();
        var errors = new List<string>();

        if (name.Length == 0) errors.Add("Program-এর নাম দিন।");
        if (name.Length > 160) errors.Add("Program-এর নাম সর্বোচ্চ ১৬০ অক্ষরের।");

        var courses = request.Courses ?? new List<CourseRequest>();
        if (courses.Count == 0) errors.Add("অন্তত একটি course যোগ করুন।");

        var cleaned = new List<(string Name, long Fee)>();
        foreach (var course in courses)
        {
            var courseName = (course.Name ?? string.Empty).Trim();
            if (courseName.Length == 0)
            {
                errors.Add("Course-এর নাম খালি রাখা যাবে না।");
                continue;
            }

            if (course.Fee < 0)
            {
                errors.Add($"'{courseName}' course-এর fee ঋণাত্মক হতে পারবে না।");
                continue;
            }

            cleaned.Add((courseName, course.Fee));
        }

        if (cleaned.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != cleaned.Count)
        {
            errors.Add("এক program-এ course-এর নাম আলাদা হতে হবে।");
        }

        if (errors.Count > 0)
        {
            throw ApiException.BadRequest("VALIDATION_FAILED", "কিছু তথ্য ঠিক নয়।", errors);
        }

        if (await _db.Programs.AnyAsync(p => p.Name == name, ct))
        {
            throw ApiException.Conflict("PROGRAM_EXISTS", "এই নামের program আগে থেকেই আছে।");
        }

        var program = new TrainingProgram
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow
        };

        foreach (var (courseName, fee) in cleaned)
        {
            program.Courses.Add(new Course
            {
                Id = Guid.NewGuid(),
                ProgramId = program.Id,
                Name = courseName,
                Fee = fee,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        _db.Programs.Add(program);
        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync(_keys.Programs);

        return ToView(program);
    }

    /// <summary>
    /// Changes the catalogue fee of a course. Students who already enrolled keep their fee
    /// snapshot, so their fee / discount / payable / due never change.
    /// </summary>
    public async Task<CourseView> UpdateFeeAsync(Guid courseId, UpdateCourseFeeRequest request, CancellationToken ct = default)
    {
        if (request.Fee < 0)
        {
            throw ApiException.BadRequest("VALIDATION_FAILED", "Fee ঋণাত্মক হতে পারবে না।",
                new[] { "Fee শূন্য বা তার বেশি হতে হবে।" });
        }

        var course = await _db.Courses.Include(c => c.Program).FirstOrDefaultAsync(c => c.Id == courseId, ct);
        if (course is null)
        {
            throw ApiException.NotFound("COURSE_NOT_FOUND", "Course পাওয়া যায়নি।");
        }

        course.Fee = request.Fee;
        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync(_keys.Programs);

        return new CourseView(
            course.Id,
            course.ProgramId,
            course.Program?.Name ?? string.Empty,
            course.Name,
            course.Fee,
            course.CreatedAt);
    }

    public static ProgramView ToView(TrainingProgram program) => new(
        program.Id,
        program.Name,
        program.Courses
            .OrderBy(c => c.Name)
            .Select(c => new CourseView(c.Id, c.ProgramId, program.Name, c.Name, c.Fee, c.CreatedAt))
            .ToList(),
        program.CreatedAt);
}
