using QuickStay.Api.Modules.Reservations.Application.ReadModels;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Queries;

public sealed record ListReservationsByUserQuery(Guid UserId, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<ReservationReadModelDto>>;
