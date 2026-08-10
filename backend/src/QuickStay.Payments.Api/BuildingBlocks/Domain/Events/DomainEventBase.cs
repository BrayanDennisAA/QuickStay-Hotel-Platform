namespace QuickStay.Payments.Api.BuildingBlocks.Domain.Events;

public abstract record DomainEventBase : IDomainEvent
{
    protected DomainEventBase(string routingKey)
    {
        RoutingKey = routingKey;
    }

    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
    public string RoutingKey { get; }
}
