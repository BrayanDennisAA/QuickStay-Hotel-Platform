namespace QuickStay.Payments.Api.Infrastructure.Messaging.Contracts;

/// <summary>
/// Local shape of Reservations' "booking.reservation.cancelled" event, as
/// seen from this service. This service depends only on this wire
/// contract - never on a Reservations C# type - which is exactly why
/// physically splitting the process didn't require touching this file.
/// </summary>
public sealed record ReservationCancelledIntegrationEvent(
    Guid EventId,
    Guid ReservationId,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    string Reason,
    DateTime OccurredAt);
