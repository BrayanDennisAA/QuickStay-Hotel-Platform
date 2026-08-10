namespace QuickStay.Api.Shared.Inbox;

public interface IInboxStore
{
    /// <summary>
    /// Returns true and stages an InboxMessage row if (consumerName, eventId)
    /// hasn't been seen before; returns false (no-op) if it has. The staged
    /// row is only durable once the caller's SaveChangesAsync runs - callers
    /// must persist it in the SAME transaction as the side effect it guards,
    /// otherwise a crash between the two could let a redelivery through.
    /// </summary>
    Task<bool> TryMarkNewAsync(string consumerName, Guid eventId, CancellationToken ct = default);
}
