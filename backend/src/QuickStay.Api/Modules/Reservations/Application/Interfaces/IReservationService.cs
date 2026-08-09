using QuickStay.Api.Modules.Reservations.Application.DTOs;

namespace QuickStay.Api.Modules.Reservations.Application.Interfaces;

public interface IReservationService
{
    Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken ct = default);
    Task<ReservationDto> ConfirmReservationAsync(Guid reservationId, CancellationToken ct = default);
    Task<ReservationDto> CancelReservationAsync(Guid reservationId, string reason, CancellationToken ct = default);
}
