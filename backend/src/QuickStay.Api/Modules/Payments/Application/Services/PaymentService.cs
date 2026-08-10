using QuickStay.Api.Modules.Payments.Application.DTOs;
using QuickStay.Api.Modules.Payments.Application.Interfaces;
using QuickStay.Api.Modules.Payments.Domain.Entities;
using QuickStay.Api.Modules.Payments.Domain.Enums;
using QuickStay.Api.Modules.Payments.Domain.Interfaces;
using QuickStay.Api.Shared.Domain.ValueObjects;

namespace QuickStay.Api.Modules.Payments.Application.Services;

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
        await _payments.SaveChangesAsync(ct); // <- PaymentCompleted lands in the outbox here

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

        // Nothing to compensate: either no payment was ever made for this
        // reservation, or it never completed (e.g. it already failed, or
        // it's still pending) - in both cases there's no money to give back.
        if (payment is null || payment.Status != PaymentStatus.Completed)
            return null;

        payment.Refund(reason);
        await _payments.SaveChangesAsync(ct); // <- PaymentRefunded lands in the outbox here

        return Map(payment);
    }

    private static PaymentDto Map(Payment p) => new(
        p.Id, p.ReservationId, p.Amount, p.Currency.Code, p.Method.ToString(), p.Status.ToString(), p.ProviderReference);
}
