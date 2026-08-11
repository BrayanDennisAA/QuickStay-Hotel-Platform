namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;

/// <summary>Wire shape of "booking.reservation.confirmed" for the read-model projector. See ReservationCreatedProjectionEvent for why this isn't the domain event type itself.</summary>
public sealed record ReservationConfirmedProjectionEvent(
    Guid EventId,
    Guid ReservationId,
    DateTime OccurredAt);
