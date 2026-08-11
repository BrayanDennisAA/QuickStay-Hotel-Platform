using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Application.ReadModels;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Queries;

public class ListReservationsByUserQueryHandler
    : IQueryHandler<ListReservationsByUserQuery, PagedResult<ReservationReadModelDto>>
{
    private readonly IReservationReadModelStore _readModel;

    public ListReservationsByUserQueryHandler(IReservationReadModelStore readModel)
    {
        _readModel = readModel;
    }

    public async Task<PagedResult<ReservationReadModelDto>> HandleAsync(
        ListReservationsByUserQuery query, CancellationToken ct = default)
    {
        var (items, totalCount) = await _readModel.ListByUserAsync(query.UserId, query.Page, query.PageSize, ct);

        return new PagedResult<ReservationReadModelDto>(
            items.Select(ReservationReadModelMapper.ToDto).ToList(),
            query.Page,
            query.PageSize,
            totalCount);
    }
}
