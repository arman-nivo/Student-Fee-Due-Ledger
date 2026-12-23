using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
public class StudentsController : ControllerBase
{
    private readonly StudentService _service;

    public StudentsController(StudentService service)
    {
        _service = service;
    }

    /// <summary>Enrolls a student and returns the course wise fee, discount and payable.</summary>
    [HttpPost("/students")]
    [ProducesResponseType(typeof(StudentDetailsView), StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentDetailsView>> Create([FromBody] CreateStudentRequest request, CancellationToken ct)
    {
        var student = await _service.EnrollAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { studentId = student.Id }, student);
    }

    /// <summary>Lists all students with their payable, paid and due amounts. Supports ?search= by name or mobile.</summary>
    [HttpGet("/students")]
    [ProducesResponseType(typeof(IEnumerable<StudentSummaryView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<StudentSummaryView>>> GetAll([FromQuery] string? search, CancellationToken ct)
    {
        var students = await _service.ListAsync(search, ct);
        return Ok(students);
    }

    /// <summary>Full account of a single student.</summary>
    [HttpGet("/students/{studentId:guid}")]
    [ProducesResponseType(typeof(StudentDetailsView), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDetailsView>> GetById(Guid studentId, CancellationToken ct)
    {
        var student = await _service.GetDetailsAsync(studentId, ct);
        return Ok(student);
    }
}
