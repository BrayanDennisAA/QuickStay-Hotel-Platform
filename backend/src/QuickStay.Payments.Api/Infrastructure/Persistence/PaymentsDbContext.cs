using Microsoft.EntityFrameworkCore;
using QuickStay.Payments.Api.BuildingBlocks.Domain;
using QuickStay.Payments.Api.BuildingBlocks.Inbox;
using QuickStay.Payments.Api.BuildingBlocks.Outbox;
using QuickStay.Payments.Api.Domain.Entities;
using QuickStay.Payments.Api.Infrastructure.Persistence.Configurations;

namespace QuickStay.Payments.Api.Infrastructure.Persistence;

/// <summary>
/// This service's OWN database - "payments" table, its own outbox, its
/// own inbox. Nothing here is shared with the monolith's database
/// anymore: no cross-schema joins, no shared connection string. The only
/// thing Payments and the rest of QuickStay have in common now is the
/// RabbitMQ broker and the wire contracts of the events they exchange.
/// </summary>
public class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options)
    {
    }

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AddDomainEventsToOutbox();
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        AddDomainEventsToOutbox();
        return base.SaveChanges();
    }

    private void AddDomainEventsToOutbox()
    {
        var aggregatesWithEvents = ChangeTracker
            .Entries<IHasDomainEvents>()
            .Select(entry => entry.Entity)
            .Where(entity => entity.DomainEvents.Count > 0)
            .ToList();

        if (aggregatesWithEvents.Count == 0) return;

        foreach (var aggregate in aggregatesWithEvents)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                OutboxMessages.Add(OutboxMessage.FromDomainEvent(domainEvent));
            }

            aggregate.ClearDomainEvents();
        }
    }
}
