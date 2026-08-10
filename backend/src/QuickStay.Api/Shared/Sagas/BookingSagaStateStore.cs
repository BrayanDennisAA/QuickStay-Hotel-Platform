using Microsoft.EntityFrameworkCore;
using QuickStay.Api.Infrastructure.Persistence;

namespace QuickStay.Api.Shared.Sagas;

public class BookingSagaStateStore : IBookingSagaStateStore
{
    private readonly QuickStayDbContext _db;

    public BookingSagaStateStore(QuickStayDbContext db)
    {
        _db = db;
    }

    public async Task StartAsync(Guid reservationId, decimal amount, CancellationToken ct = default)
    {
        var exists = await _db.SagaStates.AnyAsync(s => s.ReservationId == reservationId, ct);
        if (exists) return;

        await _db.SagaStates.AddAsync(BookingSagaState.Start(reservationId, amount), ct);
    }

    public async Task MarkConfirmedAsync(Guid reservationId, Guid paymentId, string currencyCode, CancellationToken ct = default)
    {
        var state = await GetOrCreateAsync(reservationId, ct);
        state?.MarkConfirmed(paymentId, currencyCode);
    }

    public async Task MarkPaymentFailedAsync(Guid reservationId, Guid paymentId, string currencyCode, string reason, CancellationToken ct = default)
    {
        var state = await GetOrCreateAsync(reservationId, ct);
        state?.MarkPaymentFailed(paymentId, currencyCode, reason);
    }

    public async Task MarkCancelledAsync(Guid reservationId, string reason, CancellationToken ct = default)
    {
        var state = await GetOrCreateAsync(reservationId, ct);
        state?.MarkCancelled(reason);
    }

    public async Task MarkRefundedAsync(Guid reservationId, Guid paymentId, CancellationToken ct = default)
    {
        var state = await _db.SagaStates.FirstOrDefaultAsync(s => s.ReservationId == reservationId, ct);
        state?.MarkRefunded(paymentId);
    }

    // Defensive: if for some reason the saga row is missing (e.g. state predates
    // this feature, or was created out of band) we don't want the consumer to
    // blow up - the aggregate-level compensation is what actually matters.
    private async Task<BookingSagaState?> GetOrCreateAsync(Guid reservationId, CancellationToken ct)
    {
        var state = await _db.SagaStates.FirstOrDefaultAsync(s => s.ReservationId == reservationId, ct);
        return state;
    }
}
