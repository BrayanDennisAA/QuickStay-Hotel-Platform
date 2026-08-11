using QuickStay.Api.Modules.Reservations.Application.DTOs;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Commands;

public sealed record CancelReservationCommand(Guid ReservationId, string Reason) : ICommand<ReservationDto>;
