namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;

/// <summary>
/// Wire shape of "booking.reservation.created" for the read-model
/// projector. Deliberately NOT a deserialization target of the domain
/// event type itself: DomainEventBase.EventId/OccurredAt are get-only
/// (no init/setter), so JsonSerializer.Deserialize into ReservationCreated
/// directly would silently give every message a fresh random EventId
/// (from the property's field initializer) instead of the original one -
/// which would quietly break the inbox idempotency check. A plain
/// contract with EventId as a real constructor parameter avoids that.
/// </summary>
public sealed record ReservationCreatedProjectionEvent(
    Guid EventId,
    Guid ReservationId,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Guests,
    decimal TotalAmount,
    DateTime OccurredAt);
