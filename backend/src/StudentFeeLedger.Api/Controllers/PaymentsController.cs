using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _service;
    private readonly StudentService _students;

    public PaymentsController(PaymentService service, StudentService students)
    {
        _service = service;
        _students = students;
    }

    /// <summary>Takes money from a student. Send an Idempotency-Key header to make retries safe.</summary>
    [HttpPost("/students/{studentId:guid}/payments")]
    [ProducesResponseType(typeof(PaymentView), StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentView>> Create(
        Guid studentId,
        [FromBody] CreatePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var result = await _service.CreateAsync(studentId, request, idempotencyKey, ct);

        // A replay of an already booked request answers 200 instead of 201.
        if (result.Replayed)
        {
            return Ok(result.View);
        }

        return CreatedAtAction(nameof(GetStudentPayments), new { studentId }, result.View);
    }

    /// <summary>Reverses a payment. A payment can be reversed only once.</summary>
    [HttpPost("/payments/{paymentId:guid}/reversal")]
    [ProducesResponseType(typeof(ReversalView), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReversalView>> Reverse(
        Guid paymentId,
        [FromBody] CreateReversalRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var reversal = await _service.ReverseAsync(paymentId, request, idempotencyKey, ct);
        return StatusCode(StatusCodes.Status201Created, reversal);
    }

    /// <summary>All payments of one student.</summary>
    [HttpGet("/students/{studentId:guid}/payments")]
    [ProducesResponseType(typeof(IEnumerable<PaymentView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PaymentView>>> GetStudentPayments(Guid studentId, CancellationToken ct)
    {
        var details = await _students.GetDetailsAsync(studentId, ct);
        return Ok(details.Payments);
    }
}
