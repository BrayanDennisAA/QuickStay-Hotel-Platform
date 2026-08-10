namespace QuickStay.Api.Shared.Sagas;

/// <summary>
/// Status of a single booking saga instance (one per Reservation).
/// This is NOT a state machine that drives behavior - the saga is
/// choreographed (Reservations and Payments react to each other's
/// events independently). This enum only reflects, for observability,
/// which step the saga last reached.
/// </summary>
public enum BookingSagaStatus
{
    /// <summary>Reservation created, waiting for a payment outcome.</summary>
    AwaitingPayment,

    /// <summary>PaymentCompleted observed -> reservation confirmed.</summary>
    Confirmed,

    /// <summary>PaymentFailed observed -> reservation cancelled (compensation).</summary>
    PaymentFailed,

    /// <summary>Reservation cancelled for a reason other than payment failure (e.g. user cancel).</summary>
    Cancelled,

    /// <summary>ReservationCancelled observed after a completed payment -> payment refunded (compensation).</summary>
    Refunded
}
