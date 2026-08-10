namespace QuickStay.Payments.Api.BuildingBlocks.Inbox;

public interface IInboxStore
{
    Task<bool> TryMarkNewAsync(string consumerName, Guid eventId, CancellationToken ct = default);
}
