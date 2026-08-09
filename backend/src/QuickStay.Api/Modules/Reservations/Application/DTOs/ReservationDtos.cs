namespace QuickStay.Api.Modules.Reservations.Application.DTOs;

public sealed record CreateReservationRequest(
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Guests,
    decimal TotalAmount);

public sealed record CancelReservationRequest(string Reason);

public sealed record ReservationDto(
    Guid Id,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Guests,
    decimal TotalAmount,
    string Status);
