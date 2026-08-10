namespace QuickStay.Payments.Api.BuildingBlocks.Inbox;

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
