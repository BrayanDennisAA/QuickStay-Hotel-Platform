using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Modules.Reservations.Domain.Entities;

namespace QuickStay.Api.Modules.Reservations.Application.Commands;

internal static class ReservationMapper
{
    public static ReservationDto ToDto(Reservation r) => new(
        r.Id, r.HotelId, r.RoomTypeId, r.UserId, r.CheckInDate, r.CheckOutDate, r.Guests, r.TotalAmount, r.Status.ToString());
}
