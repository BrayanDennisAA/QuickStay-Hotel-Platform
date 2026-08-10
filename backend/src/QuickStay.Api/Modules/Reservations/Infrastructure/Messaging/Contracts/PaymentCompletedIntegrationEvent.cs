namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;

/// <summary>
/// Local shape of Payments' "payment.payment.completed" event, as seen
/// from Reservations. Deliberately NOT a reference to
/// QuickStay.Api.Modules.Payments.Domain.Events.PaymentCompleted - a saga
/// consumer should only depend on the wire contract, not the other
/// module's domain type, the same way it would if Payments were already
/// a separate service.
/// </summary>
public sealed record PaymentCompletedIntegrationEvent(
    Guid EventId,
    Guid PaymentId,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string ProviderReference,
    DateTime OccurredAt);
