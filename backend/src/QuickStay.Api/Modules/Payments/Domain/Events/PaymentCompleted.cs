using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Modules.Payments.Domain.Events;

public sealed record PaymentCompleted(
    Guid PaymentId,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string ProviderReference) : DomainEventBase("payment.payment.completed");
