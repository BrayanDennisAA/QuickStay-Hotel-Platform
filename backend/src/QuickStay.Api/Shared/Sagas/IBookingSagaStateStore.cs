namespace QuickStay.Api.Shared.Sagas;

/// <summary>
/// Writes to the saga_states tracker. All methods only stage changes on
/// the current DbContext's change tracker - nothing is persisted until
/// the caller's own SaveChangesAsync runs, so the saga-state update lands
/// in the SAME transaction as the aggregate change and outbox row that
/// triggered it.
/// </summary>
public interface IBookingSagaStateStore
{
    Task StartAsync(Guid reservationId, decimal amount, CancellationToken ct = default);
    Task MarkConfirmedAsync(Guid reservationId, Guid paymentId, string currencyCode, CancellationToken ct = default);
    Task MarkPaymentFailedAsync(Guid reservationId, Guid paymentId, string currencyCode, string reason, CancellationToken ct = default);
    Task MarkCancelledAsync(Guid reservationId, string reason, CancellationToken ct = default);
    Task MarkRefundedAsync(Guid reservationId, Guid paymentId, CancellationToken ct = default);
}
