namespace QuickStay.Api.Shared.Cqrs;

/// <summary>
/// Marker for a write-side use case that mutates state and returns
/// <typeparamref name="TResult"/> (typically a DTO reflecting the
/// aggregate right after the mutation). One record per use case, one
/// handler per record - see ICommandHandler.
/// </summary>
public interface ICommand<TResult>;
