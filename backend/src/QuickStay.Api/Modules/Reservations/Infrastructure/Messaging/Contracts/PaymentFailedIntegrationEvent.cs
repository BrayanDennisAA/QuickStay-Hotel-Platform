namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;

/// <summary>Local shape of Payments' "payment.payment.failed" event, as seen from Reservations.</summary>
public sealed record PaymentFailedIntegrationEvent(
    Guid EventId,
    Guid PaymentId,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string Reason,
    DateTime OccurredAt);
