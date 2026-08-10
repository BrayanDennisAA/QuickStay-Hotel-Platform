using Microsoft.AspNetCore.Mvc;
using QuickStay.Api.Modules.Payments.Application.DTOs;
using QuickStay.Api.Modules.Payments.Application.Interfaces;

namespace QuickStay.Api.Modules.Payments.Api.Controllers;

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

    /// <summary>
    /// Manual trigger for the compensating refund. Normally this fires on
    /// its own via PaymentsSagaConsumerService reacting to
    /// booking.reservation.cancelled - this endpoint exists for
    /// demoing/testing the compensation without going through the whole
    /// event round trip.
    /// </summary>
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
