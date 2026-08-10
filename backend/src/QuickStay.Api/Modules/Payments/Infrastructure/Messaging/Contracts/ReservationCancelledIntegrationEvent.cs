namespace QuickStay.Api.Modules.Payments.Infrastructure.Messaging.Contracts;

/// <summary>
/// Local shape of Reservations' "booking.reservation.cancelled" event, as
/// seen from Payments. See PaymentCompletedIntegrationEvent for why this
/// isn't just a reference to the Reservations domain event type.
/// </summary>
public sealed record ReservationCancelledIntegrationEvent(
    Guid EventId,
    Guid ReservationId,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    string Reason,
    DateTime OccurredAt);
