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
}
