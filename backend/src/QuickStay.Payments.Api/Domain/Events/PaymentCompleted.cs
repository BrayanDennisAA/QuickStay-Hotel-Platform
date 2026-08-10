using QuickStay.Payments.Api.BuildingBlocks.Domain.Events;

namespace QuickStay.Payments.Api.Domain.Events;

public sealed record PaymentCompleted(
    Guid PaymentId,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string ProviderReference) : DomainEventBase("payment.payment.completed");
