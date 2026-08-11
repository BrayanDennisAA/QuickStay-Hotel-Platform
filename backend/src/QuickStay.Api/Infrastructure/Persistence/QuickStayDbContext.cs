using Microsoft.EntityFrameworkCore;
using QuickStay.Api.Modules.Availability.Domain.Entities;
using QuickStay.Api.Modules.Availability.Infrastructure.Persistence.Seed;
using QuickStay.Api.Modules.Catalog.Domain.Entities;
using QuickStay.Api.Modules.Catalog.Infrastructure.Persistence.Configurations;
using QuickStay.Api.Modules.Catalog.Infrastructure.Persistence.Seed;
using QuickStay.Api.Modules.Reservations.Domain.Entities;
using QuickStay.Api.Modules.Reservations.Infrastructure.Persistence.Configurations;
using QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;
using QuickStay.Api.Shared.Domain;
using QuickStay.Api.Shared.Inbox;
using QuickStay.Api.Shared.Outbox;
using QuickStay.Api.Shared.Sagas;
namespace QuickStay.Api.Infrastructure.Persistence;

public class QuickStayDbContext : DbContext
{
    public QuickStayDbContext(DbContextOptions<QuickStayDbContext> options) : base(options)
    {
    }

    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    // Saga choreography plumbing (shared kernel, like the Outbox above):
    // BookingSagaState is written by both Reservations and Payments saga
    // consumers; InboxMessage is the idempotency guard each of them checks
    // before acting on a redelivered event.
    public DbSet<BookingSagaState> SagaStates => Set<BookingSagaState>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    // CQRS read side: the query-optimized, denormalized projection of
    // Reservations, kept in sync only by ReservationReadModelProjectionConsumer
    // reacting to events. Never written to by command handlers.
    public DbSet<ReservationReadModel> ReservationReadModels => Set<ReservationReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new HotelConfiguration());
        modelBuilder.ApplyConfiguration(new RoomTypeConfiguration());
        modelBuilder.ApplyConfiguration(new InvetoryConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new BookingSagaStateConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationReadModelConfiguration());

        modelBuilder.SeedHotels();
        modelBuilder.SeedRoomType();
        modelBuilder.SeedInventories();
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
