using QuickStay.Api.Modules.Payments.Domain.Entities;

namespace QuickStay.Api.Modules.Payments.Domain.Interfaces;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    
    /// <summary>Latest payment for a reservation - used by the compensation
    /// path (refund) when a reservation gets cancelled after paying.</summary>
    Task<Payment?> GetByReservationIdAsync(Guid reservationId, CancellationToken ct = default);
    Task AddAsync(Payment payment, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
