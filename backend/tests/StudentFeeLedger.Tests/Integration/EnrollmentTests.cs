using System.Net;
using StudentFeeLedger.Tests.Infrastructure;

namespace StudentFeeLedger.Tests.Integration;

public class EnrollmentTests : IntegrationTestBase
{
    [Fact]
    public async Task Discount_is_rounded_half_up_and_split_over_the_courses()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Enrollment branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Rounding batch", 875, 1000);

        var response = await Api.PostAsync<StudentResponse>("/students", new
        {
            name = "Rafi",
            mobile = "01700000001",
            branchId,
            programId,
            courseIds,
            discountPercent = 10m
        });

        Assert.Equal(HttpStatusCode.Created, response.Status);
        var student = response.Body!;

        Assert.Equal(1875, student.TotalFee);
        Assert.Equal(188, student.TotalDiscount);
        Assert.Equal(1687, student.TotalPayable);
        Assert.Equal(188, student.Courses.Sum(course => course.Discount));
        Assert.Equal(1687, student.Courses.Sum(course => course.Payable));
    }

    [Fact]
    public async Task Changing_a_course_fee_does_not_change_an_enrolled_student()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Snapshot branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Snapshot batch", 15000);

        var studentId = await TestData.EnrollAsync(Api, branchId, programId, courseIds, 15m);

        var courseId = courseIds[0];
        var update = await Api.PatchAsync<CourseResponse>("/courses/" + courseId, new { fee = 25000 });
        Assert.Equal(HttpStatusCode.OK, update.Status);
        Assert.Equal(25000, update.Body!.Fee);

        var after = await Api.GetAsync<StudentResponse>("/students/" + studentId);
        Assert.Equal(HttpStatusCode.OK, after.Status);
        Assert.Equal(15000, after.Body!.TotalFee);
        Assert.Equal(12750, after.Body.TotalPayable);
        Assert.Equal(12750, after.Body.Due);
    }

    [Theory]
    [InlineData("123", 0)]
    [InlineData("01700000001", 150)]
    [InlineData("01700000001", 10.555)]
    public async Task Invalid_enrollment_input_is_rejected(string mobile, decimal discountPercent)
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Validation branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Validation batch", 1000);

        var response = await Api.PostAsync<StudentResponse>("/students", new
        {
            name = "Invalid",
            mobile,
            branchId,
            programId,
            courseIds,
            discountPercent
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Contains("error", response.Raw);
    }

    [Fact]
    public async Task A_course_from_another_program_cannot_be_selected()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Mismatch branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "First batch", 1000);
        var (_, otherCourseIds) = await TestData.CreateProgramAsync(Api, "Second batch", 2000);

        var response = await Api.PostAsync<StudentResponse>("/students", new
        {
            name = "Mismatch",
            mobile = "01700000002",
            branchId,
            programId,
            courseIds = new[] { courseIds[0], otherCourseIds[0] },
            discountPercent = 0m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
    }

    [Fact]
    public async Task Students_can_be_searched_by_name_and_by_mobile()
    {
        var branchId = await TestData.CreateBranchAsync(Api, "Search branch");
        var (programId, courseIds) = await TestData.CreateProgramAsync(Api, "Search batch", 1000);
        await TestData.EnrollAsync(Api, branchId, programId, courseIds, 0m, "Unique Student Name", "01711111111");

        var byName = await Api.GetAsync<List<StudentResponse>>("/students?search=Unique%20Student");
        Assert.Equal(HttpStatusCode.OK, byName.Status);
        Assert.Single(byName.Body!);

        var byMobile = await Api.GetAsync<List<StudentResponse>>("/students?search=01711111111");
        Assert.Single(byMobile.Body!);
    }
}
