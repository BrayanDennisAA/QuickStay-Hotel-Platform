namespace QuickStay.Api.Modules.Reservations.Application.ReadModels;

public sealed record ReservationReadModelDto(
    Guid ReservationId,
    Guid HotelId,
    Guid RoomTypeId,
    Guid UserId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Guests,
    decimal TotalAmount,
    string Status,
    string? CancellationReason,
    DateTime CreatedAt,
    DateTime UpdatedAt);
