namespace QuickStay.Payments.Api.BuildingBlocks.Domain;

public abstract class EntityBase<TId>
{
    public TId Id { get; protected set; } = default!;
}
