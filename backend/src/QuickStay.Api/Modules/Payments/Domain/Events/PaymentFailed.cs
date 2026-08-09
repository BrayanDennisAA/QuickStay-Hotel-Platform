using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Modules.Payments.Domain.Events;

public sealed record PaymentFailed(
    Guid PaymentId,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string Reason) : DomainEventBase("payment.payment.failed");
