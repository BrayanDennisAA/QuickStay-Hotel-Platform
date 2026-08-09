using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Modules.Reservations.Domain.Events;

public sealed record ReservationCancelled(
    Guid ReservationId,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    string Reason) : DomainEventBase("booking.reservation.cancelled");
