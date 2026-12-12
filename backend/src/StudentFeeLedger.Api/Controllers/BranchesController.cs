using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
public class BranchesController : ControllerBase
{
    private readonly BranchService _service;

    public BranchesController(BranchService service)
    {
        _service = service;
    }

    /// <summary>Creates a branch (counter location).</summary>
    [HttpPost("/branches")]
    [ProducesResponseType(typeof(BranchView), StatusCodes.Status201Created)]
    public async Task<ActionResult<BranchView>> Create([FromBody] CreateBranchRequest request, CancellationToken ct)
    {
        var branch = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { id = branch.Id }, branch);
    }

    /// <summary>Lists all branches.</summary>
    [HttpGet("/branches")]
    [ProducesResponseType(typeof(IEnumerable<BranchView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<BranchView>>> GetAll(CancellationToken ct)
    {
        var branches = await _service.GetAllAsync(ct);
        return Ok(branches);
    }
}
