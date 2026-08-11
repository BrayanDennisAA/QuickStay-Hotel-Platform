using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Domain.Entities;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Shared.Cqrs;
using QuickStay.Api.Shared.Sagas;

namespace QuickStay.Api.Modules.Reservations.Application.Commands;

public class CreateReservationCommandHandler : ICommandHandler<CreateReservationCommand, ReservationDto>
{
    private readonly IReservationRepository _reservations;
    private readonly IBookingSagaStateStore _sagaState;

    public CreateReservationCommandHandler(IReservationRepository reservations, IBookingSagaStateStore sagaState)
    {
        _reservations = reservations;
        _sagaState = sagaState;
    }

    public async Task<ReservationDto> HandleAsync(CreateReservationCommand command, CancellationToken ct = default)
    {
        // NOTE: on purpose this does not yet call Availability to place a hold.
        // That's out of scope for this iteration of the saga (Reservation + Payment only).
        var reservation = Reservation.Create(
            command.HotelId,
            command.RoomTypeId,
            command.UserId,
            command.CheckInDate,
            command.CheckOutDate,
            command.Guests,
            command.TotalAmount);

        await _reservations.AddAsync(reservation, ct);

        // Kicks off the choreographed booking saga: from here on,
        // Payments and Reservations react to each other's events on their
        // own (see ReservationsSagaConsumerService / PaymentsSagaConsumerService).
        // The read-model projection (ReservationReadModelProjectionConsumer)
        // reacts to the same ReservationCreated event independently.
        await _sagaState.StartAsync(reservation.Id, reservation.TotalAmount, ct);

        await _reservations.SaveChangesAsync(ct); // <- domain events are moved into the outbox right here

        return ReservationMapper.ToDto(reservation);
    }
}
