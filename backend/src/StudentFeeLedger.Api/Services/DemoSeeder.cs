using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Puts a small demo data set in an empty database so the UI can be explored right away.
/// Set SEED_DEMO_DATA=false to start completely empty.
/// </summary>
public static class DemoSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Branches.AnyAsync(ct)) return;

        var now = DateTimeOffset.UtcNow;

        var dhanmondi = new Branch { Id = Guid.NewGuid(), Name = "ধানমন্ডি শাখা", Code = 1, CreatedAt = now };
        var gulshan = new Branch { Id = Guid.NewGuid(), Name = "গুলশান শাখা", Code = 2, CreatedAt = now };
        db.Branches.AddRange(dhanmondi, gulshan);

        var web = new TrainingProgram { Id = Guid.NewGuid(), Name = "Web Development - Spring 2027 Batch", CreatedAt = now };
        web.Courses.Add(new Course { Id = Guid.NewGuid(), ProgramId = web.Id, Name = "Frontend", Fee = 15000, CreatedAt = now });
        web.Courses.Add(new Course { Id = Guid.NewGuid(), ProgramId = web.Id, Name = "Backend", Fee = 18000, CreatedAt = now });
        web.Courses.Add(new Course { Id = Guid.NewGuid(), ProgramId = web.Id, Name = "Database", Fee = 12000, CreatedAt = now });

        var graphic = new TrainingProgram { Id = Guid.NewGuid(), Name = "Graphic Design - Spring 2027 Batch", CreatedAt = now };
        graphic.Courses.Add(new Course { Id = Guid.NewGuid(), ProgramId = graphic.Id, Name = "Photoshop", Fee = 10000, CreatedAt = now });
        graphic.Courses.Add(new Course { Id = Guid.NewGuid(), ProgramId = graphic.Id, Name = "Illustrator", Fee = 9000, CreatedAt = now });

        db.Programs.AddRange(web, graphic);
        await db.SaveChangesAsync(ct);

        var webCourses = web.Courses.OrderBy(c => c.Name).ToList();

        AddStudent(db, dhanmondi, web, webCourses, new[] { webCourses[0], webCourses[1] }, 15m, "রাফেদ শাহ", "01712345678");
        AddStudent(db, dhanmondi, web, webCourses, new[] { webCourses[2] }, 0m, "তানভীর আহমেদ", "01812345678");
        AddStudent(db, gulshan, web, webCourses, webCourses, 10m, "নুসরাত জাহান", "01912345678");
        AddStudent(db, gulshan, graphic, graphic.Courses.OrderBy(c => c.Name).ToList(),
            graphic.Courses.OrderBy(c => c.Name).Take(1).ToList(), 0m, "সাদিয়া ইসলাম", "01612345678");

        await db.SaveChangesAsync(ct);
    }

    private static void AddStudent(
        AppDbContext db,
        Branch branch,
        TrainingProgram program,
        IReadOnlyList<Course> allCourses,
        IReadOnlyList<Course> selected,
        decimal discountPercent,
        string name,
        string mobile)
    {
        var fees = selected.Select(c => c.Fee).ToList();
        var totalFee = fees.Sum();
        var totalDiscount = MoneyCalculator.CalculateDiscount(totalFee, discountPercent);
        var allocations = MoneyCalculator.AllocateDiscount(fees, discountPercent);

        var student = new Student
        {
            Id = Guid.NewGuid(),
            Name = name,
            Mobile = mobile,
            BranchId = branch.Id,
            ProgramId = program.Id,
            DiscountPercent = discountPercent,
            TotalFee = totalFee,
            TotalDiscount = totalDiscount,
            TotalPayable = totalFee - totalDiscount,
            EnrolledAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        for (var i = 0; i < selected.Count; i++)
        {
            student.StudentCourses.Add(new StudentCourse
            {
                Id = Guid.NewGuid(),
                StudentId = student.Id,
                CourseId = selected[i].Id,
                CourseName = selected[i].Name,
                Fee = fees[i],
                Discount = allocations[i],
                Payable = fees[i] - allocations[i]
            });
        }

        db.Students.Add(student);
    }
}
