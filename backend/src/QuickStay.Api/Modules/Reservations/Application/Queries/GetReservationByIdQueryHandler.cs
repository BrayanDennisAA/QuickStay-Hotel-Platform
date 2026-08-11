using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Application.ReadModels;
using QuickStay.Api.Shared.Cqrs;

namespace QuickStay.Api.Modules.Reservations.Application.Queries;

public class GetReservationByIdQueryHandler : IQueryHandler<GetReservationByIdQuery, ReservationReadModelDto?>
{
    private readonly IReservationReadModelStore _readModel;

    public GetReservationByIdQueryHandler(IReservationReadModelStore readModel)
    {
        _readModel = readModel;
    }

    public async Task<ReservationReadModelDto?> HandleAsync(GetReservationByIdQuery query, CancellationToken ct = default)
    {
        var row = await _readModel.GetByIdAsync(query.ReservationId, ct);
        return row is null ? null : ReservationReadModelMapper.ToDto(row);
    }
}
