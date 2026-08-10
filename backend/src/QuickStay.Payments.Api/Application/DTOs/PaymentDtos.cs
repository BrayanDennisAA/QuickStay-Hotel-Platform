using QuickStay.Payments.Api.Domain.Enums;

namespace QuickStay.Payments.Api.Application.DTOs;

public sealed record CreatePaymentRequest(
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string CurrencySymbol,
    string CurrencyName,
    PaymentMethod Method);

public sealed record CompletePaymentRequest(string ProviderReference);

public sealed record FailPaymentRequest(string Reason);

public sealed record RefundPaymentRequest(string Reason);

public sealed record PaymentDto(
    Guid Id,
    Guid ReservationId,
    decimal Amount,
    string CurrencyCode,
    string Method,
    string Status,
    string? ProviderReference);
