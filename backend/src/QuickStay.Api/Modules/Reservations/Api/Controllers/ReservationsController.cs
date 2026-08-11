using Microsoft.AspNetCore.Mvc;
using QuickStay.Api.Modules.Reservations.Application.Commands;
using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Application.Queries;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Api.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public ReservationsController(IDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    // --- Commands (write side) ---

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        try
        {
            var command = new CreateReservationCommand(
                request.HotelId, request.RoomTypeId, request.UserId,
                request.CheckInDate, request.CheckOutDate, request.Guests, request.TotalAmount);

            var result = await _dispatcher.Send(command, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _dispatcher.Send(new ConfirmReservationCommand(id), ct);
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

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelReservationRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _dispatcher.Send(new CancelReservationCommand(id, request.Reason), ct);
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

    // --- Queries (read side) - served entirely from reservation_read_models,
    // never from the write-side repository. Eventually consistent with the
    // command side: right after Create/Confirm/Cancel, a GET here may still
    // show the previous state for a brief moment until the projector catches
    // up (see ReservationReadModelProjectionConsumer). Commands already
    // return the fresh state directly, so callers don't need to poll GET
    // immediately after their own write. ---

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _dispatcher.Send(new GetReservationByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> ListByUser(
        [FromQuery] Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (userId == Guid.Empty)
            return BadRequest("userId is required");

        var result = await _dispatcher.Send(new ListReservationsByUserQuery(userId, page, pageSize), ct);
        return Ok(result);
    }
}
