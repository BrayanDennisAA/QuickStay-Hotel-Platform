using System.Text.Json;
using QuickStay.Api.Shared.Domain;
using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Shared.Outbox;

/// <summary>
/// Row written in the SAME transaction as the aggregate change.
/// A background dispatcher (OutboxDispatcherService) later publishes
/// these to RabbitMQ and marks them processed. This avoids the
/// dual-write problem (DB commit succeeds but the broker publish is lost,
/// or vice versa).
/// </summary>
public class OutboxMessage : EntityBase<Guid>
{
    public string RoutingKey { get; private set; } = default!;
    public string EventType { get; private set; } = default!;
    public string Payload { get; private set; } = default!;
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? Error { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage FromDomainEvent(IDomainEvent domainEvent)
    {
        var eventType = domainEvent.GetType();

        return new OutboxMessage
        {
            Id = domainEvent.EventId,
            RoutingKey = domainEvent.RoutingKey,
            EventType = eventType.FullName ?? eventType.Name,
            Payload = JsonSerializer.Serialize(domainEvent, eventType),
            OccurredAt = domainEvent.OccurredAt
        };
    }

    public void MarkProcessed() => ProcessedAt = DateTime.UtcNow;

    public void MarkFailed(string error)
    {
        Attempts++;
        Error = error;
    }
}
