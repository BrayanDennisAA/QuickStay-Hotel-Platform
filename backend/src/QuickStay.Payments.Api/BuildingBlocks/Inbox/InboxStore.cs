using Microsoft.EntityFrameworkCore;
using QuickStay.Payments.Api.Infrastructure.Persistence;

namespace QuickStay.Payments.Api.BuildingBlocks.Inbox;

public class InboxStore : IInboxStore
{
    private readonly PaymentsDbContext _db;

    public InboxStore(PaymentsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> TryMarkNewAsync(string consumerName, Guid eventId, CancellationToken ct = default)
    {
        var alreadyProcessed = await _db.InboxMessages
            .AnyAsync(m => m.ConsumerName == consumerName && m.EventId == eventId, ct);

        if (alreadyProcessed) return false;

        await _db.InboxMessages.AddAsync(InboxMessage.Create(consumerName, eventId), ct);
        return true;
    }
}
