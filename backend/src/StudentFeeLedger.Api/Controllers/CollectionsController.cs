using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
public class CollectionsController : ControllerBase
{
    private readonly CollectionService _service;

    public CollectionsController(CollectionService service)
    {
        _service = service;
    }

    /// <summary>Daily collection report of a branch. ?date=YYYY-MM-DD (Bangladesh date, defaults to today).</summary>
    [HttpGet("/branches/{branchId:guid}/collections")]
    [ProducesResponseType(typeof(CollectionReportView), StatusCodes.Status200OK)]
    public async Task<ActionResult<CollectionReportView>> GetDaily(
        Guid branchId,
        [FromQuery] string? date,
        CancellationToken ct)
    {
        var report = await _service.GetDailyAsync(branchId, date, ct);
        return Ok(report);
    }

    /// <summary>Bonus report: total due of every student enrolled at the branch, grouped by program.</summary>
    [HttpGet("/branches/{branchId:guid}/due-report")]
    [ProducesResponseType(typeof(DueReportView), StatusCodes.Status200OK)]
    public async Task<ActionResult<DueReportView>> GetDueReport(Guid branchId, CancellationToken ct)
    {
        var report = await _service.GetDueReportAsync(branchId, ct);
        return Ok(report);
    }
}
