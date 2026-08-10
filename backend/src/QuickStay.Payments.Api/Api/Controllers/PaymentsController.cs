using Microsoft.AspNetCore.Mvc;
using QuickStay.Payments.Api.Application.DTOs;
using QuickStay.Payments.Api.Application.Interfaces;

namespace QuickStay.Payments.Api.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePaymentRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _paymentService.CreatePaymentAsync(request, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, [FromBody] CompletePaymentRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _paymentService.CompletePaymentAsync(id, request.ProviderReference, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/fail")]
    public async Task<IActionResult> Fail(Guid id, [FromBody] FailPaymentRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _paymentService.FailPaymentAsync(id, request.Reason, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("by-reservation/{reservationId:guid}/refund")]
    public async Task<IActionResult> Refund(Guid reservationId, [FromBody] RefundPaymentRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _paymentService.RefundByReservationIdAsync(reservationId, request.Reason, ct);
            return result is null
                ? NotFound("No completed payment found for this reservation.")
                : Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }
}
