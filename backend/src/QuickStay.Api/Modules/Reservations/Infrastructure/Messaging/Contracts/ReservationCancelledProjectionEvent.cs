namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;

/// <summary>Wire shape of "booking.reservation.cancelled" for the read-model projector. See ReservationCreatedProjectionEvent for why this isn't the domain event type itself.</summary>
public sealed record ReservationCancelledProjectionEvent(
    Guid EventId,
    Guid ReservationId,
    string Reason,
    DateTime OccurredAt);
