using QuickStay.Api.Modules.Reservations.Application.ReadModels;
using QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;

namespace QuickStay.Api.Modules.Reservations.Application.Queries;

internal static class ReservationReadModelMapper
{
    public static ReservationReadModelDto ToDto(ReservationReadModel r) => new(
        r.ReservationId, r.HotelId, r.RoomTypeId, r.UserId, r.CheckInDate, r.CheckOutDate,
        r.Guests, r.TotalAmount, r.Status, r.CancellationReason, r.CreatedAt, r.UpdatedAt);
}
