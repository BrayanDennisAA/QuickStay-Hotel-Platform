using QuickStay.Payments.Api.BuildingBlocks.Domain;
using QuickStay.Payments.Api.BuildingBlocks.Domain.ValueObjects;
using QuickStay.Payments.Api.Domain.Enums;
using QuickStay.Payments.Api.Domain.Events;

namespace QuickStay.Payments.Api.Domain.Entities
{
    public class Payment : AggregateRoot<Guid>
    {
        public Guid ReservationId { get; private set; }
        public decimal Amount { get; private set; }
        public Currency Currency { get; private set; } = default!;
        public PaymentMethod Method { get; private set; } = PaymentMethod.CreditCard;
        public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
        public string? ProviderReference { get; private set; }

        private Payment() { }

        public static Payment Create(Guid reservationId, decimal amount, Currency currency, PaymentMethod method)
        {
            if (amount <= 0)
                throw new InvalidOperationException("amount must be greater than zero.");

            return new Payment
            {
                Id = Guid.NewGuid(),
                ReservationId = reservationId,
                Amount = amount,
                Currency = currency,
                Method = method,
                Status = PaymentStatus.Pending
            };
        }

        public void Complete(string providerReference)
        {
            if (Status != PaymentStatus.Pending)
                throw new InvalidOperationException($"Cannot complete a payment in status {Status}.");

            Status = PaymentStatus.Completed;
            ProviderReference = providerReference;

            AddDomainEvent(new PaymentCompleted(Id, ReservationId, Amount, Currency.Code, providerReference));
        }

        public void Fail(string reason)
        {
            if (Status != PaymentStatus.Pending)
                throw new InvalidOperationException($"Cannot fail a payment in status {Status}.");

            Status = PaymentStatus.Failed;

            AddDomainEvent(new PaymentFailed(Id, ReservationId, Amount, Currency.Code, reason));
        }

        /// <summary>
        /// Compensating action for the booking saga: only a completed payment
        /// can be refunded, and only once. Triggered when a reservation gets
        /// cancelled after its payment already went through (see
        /// PaymentsSagaConsumerService, which reacts to booking.reservation.cancelled).
        /// </summary>
        public void Refund(string reason)
        {
            if (Status != PaymentStatus.Completed)
                throw new InvalidOperationException($"Cannot refund a payment in status {Status}.");

            Status = PaymentStatus.Refunded;

            AddDomainEvent(new PaymentRefunded(Id, ReservationId, Amount, Currency.Code, reason));
        }
    }
}
