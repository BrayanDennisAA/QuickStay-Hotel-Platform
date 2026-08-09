namespace QuickStay.Api.Shared.Domain.Events;

/// <summary>
/// A domain event: something that already happened inside an aggregate.
/// RoutingKey is the RabbitMQ topic routing key used when this event
/// crosses the module boundary as an integration event.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
    string RoutingKey { get; }
}
