using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Domain.Entities;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Shared.Sagas;

namespace QuickStay.Api.Modules.Reservations.Application.Services;

public class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservations;
    private readonly IBookingSagaStateStore _sagaState;

    public ReservationService(IReservationRepository reservations, IBookingSagaStateStore sagaState)
    {
        _reservations = reservations;
        _sagaState = sagaState;
    }

    public async Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken ct = default)
    {
        // NOTE: on purpose this does not yet call Availability to place a hold.
        // That's out of scope for this iteration of the saga (Reservation + Payment only).
        var reservation = Reservation.Create(
            request.HotelId,
            request.RoomTypeId,
            request.UserId,
            request.CheckInDate,
            request.CheckOutDate,
            request.Guests,
            request.TotalAmount);

        await _reservations.AddAsync(reservation, ct);

        // Kicks off the choreographed booking saga: from here on,
        // Payments and Reservations react to each other's events on their
        // own (see ReservationsSagaConsumerService / PaymentsSagaConsumerService).
        await _sagaState.StartAsync(reservation.Id, reservation.TotalAmount, ct);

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

        // Direct/manual cancel path (as opposed to the PaymentFailed
        // compensation path in ReservationsSagaConsumerService). Reflect it
        // in the tracker too; PaymentsSagaConsumerService will react to the
        // resulting booking.reservation.cancelled event and refund if needed.
        await _sagaState.MarkCancelledAsync(reservationId, reason, ct);

        await _reservations.SaveChangesAsync(ct);

        return Map(reservation);
    }

    private static ReservationDto Map(Reservation r) => new(
        r.Id, r.HotelId, r.RoomTypeId, r.UserId, r.CheckInDate, r.CheckOutDate, r.Guests, r.TotalAmount, r.Status.ToString());
}
