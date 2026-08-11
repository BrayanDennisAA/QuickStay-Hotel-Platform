using QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;

namespace QuickStay.Api.Modules.Reservations.Application.Interfaces;

public interface IReservationReadModelStore
{
    Task<ReservationReadModel?> GetByIdAsync(Guid reservationId, CancellationToken ct = default);

    Task<(IReadOnlyList<ReservationReadModel> Items, int TotalCount)> ListByUserAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default);

    // --- Write side of the store: only ReservationReadModelProjectionConsumer
    // calls these, in reaction to ReservationCreated/Confirmed/Cancelled. ---
    Task ApplyCreatedAsync(
        Guid reservationId, Guid hotelId, Guid roomTypeId, Guid userId,
        DateOnly checkInDate, DateOnly checkOutDate, int guests, decimal totalAmount,
        CancellationToken ct = default);

    Task ApplyConfirmedAsync(Guid reservationId, CancellationToken ct = default);

    Task ApplyCancelledAsync(Guid reservationId, string reason, CancellationToken ct = default);
}
