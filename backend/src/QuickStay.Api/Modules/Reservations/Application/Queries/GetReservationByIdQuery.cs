using QuickStay.Api.Modules.Reservations.Application.ReadModels;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Queries;

public sealed record GetReservationByIdQuery(Guid ReservationId) : IQuery<ReservationReadModelDto?>;
