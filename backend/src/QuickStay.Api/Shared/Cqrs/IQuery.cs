namespace QuickStay.Api.Shared.Cqrs;

/// <summary>
/// Marker for a read-side use case that returns <typeparamref name="TResult"/>
/// without mutating anything. Query handlers should read from a model
/// shaped for the query (a read model / projection), never from the
/// write-side aggregate repository - that's the whole point of CQRS.
/// </summary>
public interface IQuery<TResult>;
