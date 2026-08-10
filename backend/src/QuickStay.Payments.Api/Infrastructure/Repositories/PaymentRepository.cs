using Microsoft.EntityFrameworkCore;
using QuickStay.Payments.Api.Domain.Entities;
using QuickStay.Payments.Api.Domain.Interfaces;
using QuickStay.Payments.Api.Infrastructure.Persistence;

namespace QuickStay.Payments.Api.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentsDbContext _db;

    public PaymentRepository(PaymentsDbContext db)
    {
        _db = db;
    }

    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<Payment?> GetByReservationIdAsync(Guid reservationId, CancellationToken ct = default) =>
        await _db.Payments
            .Where(p => p.ReservationId == reservationId)
            .OrderByDescending(p => p.Id)
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(Payment payment, CancellationToken ct = default) =>
        await _db.Payments.AddAsync(payment, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
