using Microsoft.EntityFrameworkCore;
using QuickStay.Api.Infrastructure.Persistence;
using QuickStay.Api.Modules.Reservations.Domain.Entities;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;

namespace QuickStay.Api.Modules.Reservations.Infrastructure.Repositories;

public class ReservationRepository : IReservationRepository
{
    private readonly QuickStayDbContext _db;

    public ReservationRepository(QuickStayDbContext db)
    {
        _db = db;
    }

    // Intentionally tracked (no AsNoTracking): Confirm()/Cancel() mutate
    // the aggregate and we rely on EF's change tracker + our
    // SaveChangesAsync override to move raised domain events into the outbox.
    public async Task<Reservation?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Reservations.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task AddAsync(Reservation reservation, CancellationToken ct = default) =>
        await _db.Reservations.AddAsync(reservation, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
