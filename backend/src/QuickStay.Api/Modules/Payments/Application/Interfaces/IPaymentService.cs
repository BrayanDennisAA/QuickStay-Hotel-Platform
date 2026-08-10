using QuickStay.Api.Modules.Payments.Application.DTOs;

namespace QuickStay.Api.Modules.Payments.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentDto> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken ct = default);
    Task<PaymentDto> CompletePaymentAsync(Guid paymentId, string providerReference, CancellationToken ct = default);
    Task<PaymentDto> FailPaymentAsync(Guid paymentId, string reason, CancellationToken ct = default);

    /// <summary>Compensating action: refunds the (already completed) payment for a reservation.</summary>
    Task<PaymentDto?> RefundByReservationIdAsync(Guid reservationId, string reason, CancellationToken ct = default);
}
