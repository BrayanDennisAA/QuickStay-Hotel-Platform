namespace QuickStay.Api.Shared.Domain.Events;

/// <summary>
/// Base for concrete domain events. Each event supplies its own
/// RoutingKey, e.g. "booking.reservation.confirmed".
/// </summary>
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
