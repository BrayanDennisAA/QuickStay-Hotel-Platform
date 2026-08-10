using QuickStay.Payments.Api.BuildingBlocks.Domain.Events;

namespace QuickStay.Payments.Api.Domain.Events;

public sealed record PaymentRefunded(
    Guid PaymentId,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string Reason) : DomainEventBase("payment.payment.refunded");
