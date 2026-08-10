using QuickStay.Payments.Api.Application.DTOs;

namespace QuickStay.Payments.Api.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentDto> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken ct = default);
    Task<PaymentDto> CompletePaymentAsync(Guid paymentId, string providerReference, CancellationToken ct = default);
    Task<PaymentDto> FailPaymentAsync(Guid paymentId, string reason, CancellationToken ct = default);
    Task<PaymentDto?> RefundByReservationIdAsync(Guid reservationId, string reason, CancellationToken ct = default);
}
