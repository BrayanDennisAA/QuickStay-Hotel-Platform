namespace QuickStay.Api.Shared.Sagas;

/// <summary>
/// Read-model / tracker row for one choreographed booking saga instance
/// (Reservation created -> Payment completed/failed -> Reservation
/// confirmed/cancelled -> [Payment refunded]).
///
/// This table does NOT drive the saga - there is no orchestrator reading
/// it to decide the next step. Each module reacts to the other module's
/// events on its own (see ReservationsSagaConsumerService and
/// PaymentsSagaConsumerService) and updates this row as a side effect,
/// in the SAME transaction as its own state change. It exists purely so
/// the whole cross-module flow for a given reservation can be queried
/// and monitored in one place (stuck sagas, compensation audit trail).
///
/// Lives in Shared because, like the Outbox, both Reservations and
/// Payments write to it - it is shared-kernel infrastructure, not owned
/// by either module.
/// </summary>
public class BookingSagaState
{
    public Guid ReservationId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public decimal Amount { get; private set; }

    /// <summary>Only known once a payment settles - Reservation itself doesn't track currency.</summary>
    public string? CurrencyCode { get; private set; }

    public BookingSagaStatus Status { get; private set; }
    public string? FailureReason { get; private set; }

    public DateTime StartedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? PaymentSettledAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private BookingSagaState() { }

    public static BookingSagaState Start(Guid reservationId, decimal amount)
    {
        var now = DateTime.UtcNow;
        return new BookingSagaState
        {
            ReservationId = reservationId,
            Amount = amount,
            Status = BookingSagaStatus.AwaitingPayment,
            StartedAt = now,
            UpdatedAt = now
        };
    }

    public void MarkConfirmed(Guid paymentId, string currencyCode)
    {
        PaymentId = paymentId;
        CurrencyCode = currencyCode;
        Status = BookingSagaStatus.Confirmed;
        var now = DateTime.UtcNow;
        PaymentSettledAt = now;
        CompletedAt = now;
        UpdatedAt = now;
    }

    public void MarkPaymentFailed(Guid paymentId, string currencyCode, string reason)
    {
        PaymentId = paymentId;
        CurrencyCode = currencyCode;
        Status = BookingSagaStatus.PaymentFailed;
        FailureReason = reason;
        var now = DateTime.UtcNow;
        PaymentSettledAt = now;
        CompletedAt = now;
        UpdatedAt = now;
    }

    public void MarkCancelled(string reason)
    {
        Status = BookingSagaStatus.Cancelled;
        FailureReason = reason;
        var now = DateTime.UtcNow;
        CompletedAt = now;
        UpdatedAt = now;
    }

    public void MarkRefunded(Guid paymentId)
    {
        PaymentId = paymentId;
        Status = BookingSagaStatus.Refunded;
        var now = DateTime.UtcNow;
        CompletedAt = now;
        UpdatedAt = now;
    }
}
