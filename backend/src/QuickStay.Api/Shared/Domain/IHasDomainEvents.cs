using QuickStay.Api.Shared.Domain.Events;

namespace QuickStay.Api.Shared.Domain;

/// <summary>
/// Implemented by aggregate roots that accumulate domain events.
/// The DbContext uses this (via ChangeTracker.Entries&lt;IHasDomainEvents&gt;())
/// to find pending events on SaveChanges without depending on each module.
/// </summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents();
}
