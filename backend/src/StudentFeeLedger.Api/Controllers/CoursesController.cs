using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
public class CoursesController : ControllerBase
{
    private readonly ProgramService _service;

    public CoursesController(ProgramService service)
    {
        _service = service;
    }

    /// <summary>Changes the catalogue fee of a course. Already enrolled students are not affected.</summary>
    [HttpPatch("/courses/{courseId:guid}")]
    [ProducesResponseType(typeof(CourseView), StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseView>> UpdateFee(
        Guid courseId,
        [FromBody] UpdateCourseFeeRequest request,
        CancellationToken ct)
    {
        var course = await _service.UpdateFeeAsync(courseId, request, ct);
        return Ok(course);
    }
<<<<<<< HEAD

    [HttpPatch("/courses/{courseId:guid}/details")]
    public async Task<ActionResult<CourseView>> Update(Guid courseId, [FromBody] UpdateCourseRequest request, CancellationToken ct)
        => Ok(await _service.UpdateCourseAsync(courseId, request, ct));

    [HttpDelete("/courses/{courseId:guid}")]
    public async Task<IActionResult> Delete(Guid courseId, CancellationToken ct)
    {
        await _service.DeleteCourseAsync(courseId, ct);
        return NoContent();
    }

    [HttpPost("/programs/{programId:guid}/courses")]
    public async Task<ActionResult<CourseView>> Add(Guid programId, [FromBody] CreateCourseRequest request, CancellationToken ct)
        => Ok(await _service.AddCourseAsync(programId, request, ct));
=======
>>>>>>> origin/main
}
