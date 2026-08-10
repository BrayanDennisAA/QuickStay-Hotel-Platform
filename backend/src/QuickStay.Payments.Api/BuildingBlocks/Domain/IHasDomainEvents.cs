using QuickStay.Payments.Api.BuildingBlocks.Domain.Events;

namespace QuickStay.Payments.Api.BuildingBlocks.Domain;

public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents();
}
