using QuickStay.Api.Modules.Reservations.Domain.Enums;
using QuickStay.Api.Modules.Reservations.Domain.Events;
using QuickStay.Api.Shared.Domain;

namespace QuickStay.Api.Modules.Reservations.Domain.Entities
{
    public class Reservation : AggregateRoot<Guid>
    {
        public Guid HotelId { get; set; }
        public Guid RoomTypeId { get; set; }
        public Guid UserId { get; set; }

        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckOutDate { get; set; }
        public int Guests { get; set; }
        public decimal TotalAmount { get; set; }

        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        private Reservation() { }

        public static Reservation Create(
            Guid hotelId,
            Guid roomTypeId,
            Guid userId,
            DateOnly checkInDate,
            DateOnly checkOutDate,
            int guests,
            decimal totalAmount)
        {
            if (checkOutDate <= checkInDate)
                throw new InvalidOperationException("checkOutDate must be after checkInDate.");

            if (guests <= 0)
                throw new InvalidOperationException("guests must be greater than zero.");

            var reservation = new Reservation
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                RoomTypeId = roomTypeId,
                UserId = userId,
                CheckInDate = checkInDate,
                CheckOutDate = checkOutDate,
                Guests = guests,
                TotalAmount = totalAmount,
                Status = ReservationStatus.Pending
            };

            reservation.AddDomainEvent(new ReservationCreated(
                reservation.Id,
                hotelId,
                roomTypeId,
                userId,
                checkInDate,
                checkOutDate,
                totalAmount));

            return reservation;
        }

        public void Confirm()
        {
            if (Status != ReservationStatus.Pending)
                throw new InvalidOperationException($"Cannot confirm a reservation in status {Status}.");

            Status = ReservationStatus.Confirmed;

            AddDomainEvent(new ReservationConfirmed(
                Id, HotelId, RoomTypeId, UserId, CheckInDate, CheckOutDate, TotalAmount));
        }

        public void Cancel(string reason)
        {
            if (Status is ReservationStatus.Cancelled or ReservationStatus.Completed)
                throw new InvalidOperationException($"Cannot cancel a reservation in status {Status}.");

            Status = ReservationStatus.Cancelled;

            AddDomainEvent(new ReservationCancelled(Id, HotelId, RoomTypeId, UserId, reason));
        }
    }
}