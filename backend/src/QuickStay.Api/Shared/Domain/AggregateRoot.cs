using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Shared.Domain;

/// <summary>
/// Use this instead of EntityBase&lt;TId&gt; for entities that are the root
/// of a transactional boundary and need to raise domain events
/// (Reservation, Payment). Plain read-model / child entities
/// (Hotel, RoomType, Inventory) can keep using EntityBase directly.
/// </summary>
public abstract class AggregateRoot<TId> : EntityBase<TId>, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
