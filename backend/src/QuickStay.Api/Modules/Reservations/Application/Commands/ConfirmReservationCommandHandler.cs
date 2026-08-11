using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Commands;

public class ConfirmReservationCommandHandler : ICommandHandler<ConfirmReservationCommand, ReservationDto>
{
    private readonly IReservationRepository _reservations;

    public ConfirmReservationCommandHandler(IReservationRepository reservations)
    {
        _reservations = reservations;
    }

    public async Task<ReservationDto> HandleAsync(ConfirmReservationCommand command, CancellationToken ct = default)
    {
        var reservation = await _reservations.GetByIdAsync(command.ReservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {command.ReservationId} not found.");

        reservation.Confirm();
        await _reservations.SaveChangesAsync(ct);

        return ReservationMapper.ToDto(reservation);
    }
}
