using QuickStay.Payments.Api.BuildingBlocks.Domain.Events;

namespace QuickStay.Payments.Api.BuildingBlocks.Domain;

public abstract class AggregateRoot<TId> : EntityBase<TId>, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
