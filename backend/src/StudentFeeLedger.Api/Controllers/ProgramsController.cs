using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
public class ProgramsController : ControllerBase
{
    private readonly ProgramService _service;

    public ProgramsController(ProgramService service)
    {
        _service = service;
    }

    /// <summary>Creates a program together with its courses.</summary>
    [HttpPost("/programs")]
    [ProducesResponseType(typeof(ProgramView), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProgramView>> Create([FromBody] CreateProgramRequest request, CancellationToken ct)
    {
        var program = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { id = program.Id }, program);
    }

    /// <summary>Lists all programs with their courses and current fees.</summary>
    [HttpGet("/programs")]
    [ProducesResponseType(typeof(IEnumerable<ProgramView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProgramView>>> GetAll(CancellationToken ct)
    {
        var programs = await _service.GetAllAsync(ct);
        return Ok(programs);
    }
<<<<<<< HEAD

    [HttpPatch("/programs/{programId:guid}")]
    public async Task<ActionResult<ProgramView>> Update(Guid programId, [FromBody] UpdateProgramRequest request, CancellationToken ct)
        => Ok(await _service.UpdateProgramAsync(programId, request, ct));

    [HttpDelete("/programs/{programId:guid}")]
    public async Task<IActionResult> Delete(Guid programId, CancellationToken ct)
    {
        await _service.DeleteProgramAsync(programId, ct);
        return NoContent();
    }
=======
>>>>>>> origin/main
}
