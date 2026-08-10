namespace QuickStay.Api.Shared.Inbox;

/// <summary>
/// Marks one (consumer, integration event) pair as processed.
/// RabbitMQ gives at-least-once delivery, and a choreographed saga
/// causes real side effects (confirm/cancel a reservation, refund a
/// payment) in reaction to events - so every saga consumer MUST check
/// this table before acting, and write its own row in the same
/// transaction as the side effect, or a redelivered message would
/// confirm/cancel/refund twice.
/// </summary>
public class InboxMessage
{
    public string ConsumerName { get; private set; } = default!;
    public Guid EventId { get; private set; }
    public DateTime ProcessedAt { get; private set; }

    private InboxMessage() { }

    public static InboxMessage Create(string consumerName, Guid eventId) => new()
    {
        ConsumerName = consumerName,
        EventId = eventId,
        ProcessedAt = DateTime.UtcNow
    };
}
