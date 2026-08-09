using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Domain.Entities;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;

namespace QuickStay.Api.Modules.Reservations.Application.Services;

public class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservations;

    public ReservationService(IReservationRepository reservations)
    {
        _reservations = reservations;
    }

    public async Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken ct = default)
    {
        // NOTE: on purpose this does not yet call Availability to place a hold.
        // That belongs in a saga/orchestration step on top of this
        var reservation = Reservation.Create(
            request.HotelId,
            request.RoomTypeId,
            request.UserId,
            request.CheckInDate,
            request.CheckOutDate,
            request.Guests,
            request.TotalAmount);

        await _reservations.AddAsync(reservation, ct);
        await _reservations.SaveChangesAsync(ct); // <- domain events are moved into the outbox right here

        return Map(reservation);
    }

    public async Task<ReservationDto> ConfirmReservationAsync(Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await _reservations.GetByIdAsync(reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} not found.");

        reservation.Confirm();
        await _reservations.SaveChangesAsync(ct);

        return Map(reservation);
    }

    public async Task<ReservationDto> CancelReservationAsync(Guid reservationId, string reason, CancellationToken ct = default)
    {
        var reservation = await _reservations.GetByIdAsync(reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} not found.");

        reservation.Cancel(reason);
        await _reservations.SaveChangesAsync(ct);

        return Map(reservation);
    }

    private static ReservationDto Map(Reservation r) => new(
        r.Id, r.HotelId, r.RoomTypeId, r.UserId, r.CheckInDate, r.CheckOutDate, r.Guests, r.TotalAmount, r.Status.ToString());
}
