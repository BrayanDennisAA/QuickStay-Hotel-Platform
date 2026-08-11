using Microsoft.EntityFrameworkCore;
using QuickStay.Api.Infrastructure.Persistence;
using QuickStay.Api.Modules.Reservations.Application.Interfaces;

namespace QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;

public class ReservationReadModelStore : IReservationReadModelStore
{
    private readonly QuickStayDbContext _db;

    public ReservationReadModelStore(QuickStayDbContext db)
    {
        _db = db;
    }

    // Reads: AsNoTracking - this is the query side, nothing here is ever
    // going to be mutated and saved back through this path.
    public async Task<ReservationReadModel?> GetByIdAsync(Guid reservationId, CancellationToken ct = default) =>
        await _db.ReservationReadModels
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReservationId == reservationId, ct);

    public async Task<(IReadOnlyList<ReservationReadModel> Items, int TotalCount)> ListByUserAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.ReservationReadModels.AsNoTracking().Where(x => x.UserId == userId);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task ApplyCreatedAsync(
        Guid reservationId, Guid hotelId, Guid roomTypeId, Guid userId,
        DateOnly checkInDate, DateOnly checkOutDate, int guests, decimal totalAmount,
        CancellationToken ct = default)
    {
        var exists = await _db.ReservationReadModels.AnyAsync(x => x.ReservationId == reservationId, ct);
        if (exists) return; // redelivery already handled by the inbox, but stay defensive

        var now = DateTime.UtcNow;
        await _db.ReservationReadModels.AddAsync(new ReservationReadModel
        {
            ReservationId = reservationId,
            HotelId = hotelId,
            RoomTypeId = roomTypeId,
            UserId = userId,
            CheckInDate = checkInDate,
            CheckOutDate = checkOutDate,
            Guests = guests,
            TotalAmount = totalAmount,
            Status = "Pending",
            CreatedAt = now,
            UpdatedAt = now
        }, ct);
    }

    public async Task ApplyConfirmedAsync(Guid reservationId, CancellationToken ct = default)
    {
        var row = await _db.ReservationReadModels.FirstOrDefaultAsync(x => x.ReservationId == reservationId, ct);
        if (row is null) return; // Created projection hasn't landed yet/was lost - nothing to update

        row.Status = "Confirmed";
        row.UpdatedAt = DateTime.UtcNow;
    }

    public async Task ApplyCancelledAsync(Guid reservationId, string reason, CancellationToken ct = default)
    {
        var row = await _db.ReservationReadModels.FirstOrDefaultAsync(x => x.ReservationId == reservationId, ct);
        if (row is null) return;

        row.Status = "Cancelled";
        row.CancellationReason = reason;
        row.UpdatedAt = DateTime.UtcNow;
    }
}
