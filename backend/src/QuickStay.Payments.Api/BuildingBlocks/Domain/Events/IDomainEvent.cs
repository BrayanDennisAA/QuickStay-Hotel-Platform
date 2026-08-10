namespace QuickStay.Payments.Api.BuildingBlocks.Domain.Events;

/// <summary>
/// A domain event: something that already happened inside an aggregate.
/// RoutingKey is the RabbitMQ topic routing key used when this event
/// crosses the service boundary as an integration event.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
    string RoutingKey { get; }
}
