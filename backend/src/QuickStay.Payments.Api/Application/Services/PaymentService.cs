using QuickStay.Payments.Api.Application.DTOs;
using QuickStay.Payments.Api.Application.Interfaces;
using QuickStay.Payments.Api.BuildingBlocks.Domain.ValueObjects;
using QuickStay.Payments.Api.Domain.Entities;
using QuickStay.Payments.Api.Domain.Enums;
using QuickStay.Payments.Api.Domain.Interfaces;

namespace QuickStay.Payments.Api.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _payments;

    public PaymentService(IPaymentRepository payments)
    {
        _payments = payments;
    }

    public async Task<PaymentDto> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken ct = default)
    {
        var currency = new Currency
        {
            Code = request.CurrencyCode,
            Symbol = request.CurrencySymbol,
            Name = request.CurrencyName
        };

        var payment = Payment.Create(request.ReservationId, request.Amount, currency, request.Method);

        await _payments.AddAsync(payment, ct);
        await _payments.SaveChangesAsync(ct);

        return Map(payment);
    }

    public async Task<PaymentDto> CompletePaymentAsync(Guid paymentId, string providerReference, CancellationToken ct = default)
    {
        var payment = await _payments.GetByIdAsync(paymentId, ct)
            ?? throw new KeyNotFoundException($"Payment {paymentId} not found.");

        payment.Complete(providerReference);
        await _payments.SaveChangesAsync(ct);

        return Map(payment);
    }

    public async Task<PaymentDto> FailPaymentAsync(Guid paymentId, string reason, CancellationToken ct = default)
    {
        var payment = await _payments.GetByIdAsync(paymentId, ct)
            ?? throw new KeyNotFoundException($"Payment {paymentId} not found.");

        payment.Fail(reason);
        await _payments.SaveChangesAsync(ct);

        return Map(payment);
    }

    public async Task<PaymentDto?> RefundByReservationIdAsync(Guid reservationId, string reason, CancellationToken ct = default)
    {
        var payment = await _payments.GetByReservationIdAsync(reservationId, ct);

        if (payment is null || payment.Status != PaymentStatus.Completed)
            return null;

        payment.Refund(reason);
        await _payments.SaveChangesAsync(ct);

        return Map(payment);
    }

    private static PaymentDto Map(Payment p) => new(
        p.Id, p.ReservationId, p.Amount, p.Currency.Code, p.Method.ToString(), p.Status.ToString(), p.ProviderReference);
}
