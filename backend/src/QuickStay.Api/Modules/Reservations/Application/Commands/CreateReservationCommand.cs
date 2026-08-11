using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Commands;

public sealed record CreateReservationCommand(
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Guests,
    decimal TotalAmount) : ICommand<ReservationDto>;
