using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Modules.Reservations.Domain.Events;

public sealed record ReservationCreated(
    Guid ReservationId,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    decimal TotalAmount) : DomainEventBase("booking.reservation.created");
