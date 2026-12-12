using System.Net;

namespace StudentFeeLedger.Tests.Infrastructure;

/// <summary>Small helpers that create the data a test needs.</summary>
public static class TestData
{
    public static async Task<string> CreateBranchAsync(ApiClient client, string name)
    {
        var response = await client.PostAsync<BranchResponse>("/branches", new { name });
        if (response.Status != HttpStatusCode.Created)
        {
            throw new InvalidOperationException("Could not create branch: " + response.Raw);
        }

        return response.Body!.Id;
    }

    public static async Task<(string ProgramId, List<string> CourseIds)> CreateProgramAsync(
        ApiClient client,
        string name,
        params long[] fees)
    {
        var courses = fees.Select((fee, index) => new { name = "Course " + index, fee }).ToList();
        var response = await client.PostAsync<ProgramResponse>("/programs", new { name, courses });
        if (response.Status != HttpStatusCode.Created)
        {
            throw new InvalidOperationException("Could not create program: " + response.Raw);
        }

        return (response.Body!.Id, response.Body.Courses.Select(course => course.Id.ToString()).ToList());
    }

    public static async Task<string> EnrollAsync(
        ApiClient client,
        string branchId,
        string programId,
        IEnumerable<string> courseIds,
        decimal discountPercent = 0,
        string name = "Test Student",
        string mobile = "01700000000")
    {
        var response = await client.PostAsync<StudentResponse>("/students", new
        {
            name,
            mobile,
            branchId,
            programId,
            courseIds = courseIds.ToList(),
            discountPercent
        });

        if (response.Status != HttpStatusCode.Created)
        {
            throw new InvalidOperationException("Could not enroll student: " + response.Raw);
        }

        return response.Body!.Id;
    }
}

public record BranchResponse(string Id, string Name, int Code, long NextReceiptSeq, string ReceiptNumberPrefix);

public record CourseResponse(Guid Id, Guid ProgramId, string ProgramName, string Name, long Fee);

public record ProgramResponse(string Id, string Name, List<CourseResponse> Courses);

public record StudentCourseResponse(string CourseId, string CourseName, long Fee, long Discount, long Payable);

public record StudentResponse(
    string Id,
    string Name,
    string Mobile,
    string ProgramName,
    string BranchName,
    decimal DiscountPercent,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    DateTimeOffset EnrolledAt,
    List<StudentCourseResponse> Courses);
