using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Shared.Cqrs;
using QuickStay.Api.Shared.Sagas;

namespace QuickStay.Api.Modules.Reservations.Application.Commands;

public class CancelReservationCommandHandler : ICommandHandler<CancelReservationCommand, ReservationDto>
{
    private readonly IReservationRepository _reservations;
    private readonly IBookingSagaStateStore _sagaState;

    public CancelReservationCommandHandler(IReservationRepository reservations, IBookingSagaStateStore sagaState)
    {
        _reservations = reservations;
        _sagaState = sagaState;
    }

    public async Task<ReservationDto> HandleAsync(CancelReservationCommand command, CancellationToken ct = default)
    {
        var reservation = await _reservations.GetByIdAsync(command.ReservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {command.ReservationId} not found.");

        reservation.Cancel(command.Reason);

        // Direct/manual cancel path (as opposed to the PaymentFailed
        // compensation path in ReservationsSagaConsumerService). Reflect it
        // in the tracker too; PaymentsSagaConsumerService will react to the
        // resulting booking.reservation.cancelled event and refund if needed.
        await _sagaState.MarkCancelledAsync(command.ReservationId, command.Reason, ct);

        await _reservations.SaveChangesAsync(ct);

        return ReservationMapper.ToDto(reservation);
    }
}
