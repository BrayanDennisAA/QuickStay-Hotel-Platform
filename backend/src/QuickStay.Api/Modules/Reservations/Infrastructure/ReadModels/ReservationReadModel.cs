namespace QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;

/// <summary>
/// The query side's own model, kept eventually consistent with the
/// write-side <c>Reservation</c> aggregate by
/// <see cref="Messaging.ReservationReadModelProjectionConsumer"/>. Deliberately
/// NOT the aggregate: no invariants, no domain events, just the flat
/// shape the API's GET endpoints need. If a query ever needs a field the
/// aggregate doesn't raise in an event, add it to the event first (see
/// ReservationCreated.Guests) rather than reading the write-side table
/// here - that would defeat the point of having a read model.
/// </summary>
public class ReservationReadModel
{
    public Guid ReservationId { get; set; }
    public Guid HotelId { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid UserId { get; set; }

    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Guests { get; set; }
    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = default!;
    public string? CancellationReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
