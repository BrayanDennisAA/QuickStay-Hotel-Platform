namespace QuickStay.Api.Shared.Cqrs;

/// <summary>
/// Routes a command or query to its single handler. Controllers depend
/// only on this, never on a concrete handler - that's what keeps
/// Commands/Queries swappable and testable in isolation.
/// </summary>
public interface IDispatcher
{
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default);
    Task<TResult> Send<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}
