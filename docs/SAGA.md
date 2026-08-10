# Booking Saga: Reservations + Payments (Choreography)

## Why

Booking a room touches two aggregates that must never disagree:
`Reservation` and `Payment`. A single local transaction can't span both
(they're separate aggregates, and this is explicitly meant to evolve into
separate services later). This is the textbook case for a **saga**:
break the business transaction into a sequence of local transactions,
each with a compensating action if a later step fails.

## Why choreography (not orchestration)

No central coordinator decides "what happens next." Each module reacts
to the other module's events on its own, the same way `NotificationsConsumerService`
already reacts to booking/payment events. This keeps the pattern
consistent with the rest of the codebase and keeps each module
independently extractable into its own service later - neither one has
to know the other exists, only the shape of the event on the wire.

The trade-off: no single place to *read* "what's the state of this
saga" the way an orchestrator's state machine would give you for free.
`saga_states` exists specifically to fill that gap (see below).

## The flow

```
POST /reservations
  Reservation.Create() -> Pending
  saga_states row inserted -> AwaitingPayment
  event: booking.reservation.created

POST /payments (client-initiated: user pays)
  Payment.Create() -> Pending

POST /payments/{id}/complete  or  POST /payments/{id}/fail
  event: payment.payment.completed  |  payment.payment.failed
        |                                  |
        v                                  v
ReservationsSagaConsumerService (reservations.saga.q)
  completed -> Reservation.Confirm()          -> saga_states: Confirmed
  failed    -> Reservation.Cancel() [COMPENSATION] -> saga_states: PaymentFailed
                     |
                     v (booking.reservation.cancelled)
        PaymentsSagaConsumerService (payments.saga.q)
          if a payment for it was Completed:
            Payment.Refund() [COMPENSATION]    -> saga_states: Refunded
          otherwise: no-op (nothing to compensate)
```

A reservation can also be cancelled directly by the user
(`POST /reservations/{id}/cancel`) - that goes through the same
`booking.reservation.cancelled` event, so `PaymentsSagaConsumerService`
refunds it exactly the same way as a payment-failure-triggered
cancellation. One compensation path, two triggers.

## Building blocks

- **`Shared/Sagas/BookingSagaState`** (`saga_states` table) - one row per
  reservation, updated by both modules as their own compensations/steps
  land. This is a **tracker for observability**, not a driver of
  behavior - deleting the table wouldn't change what the saga does,
  only what you can query about it.
- **`Shared/Inbox/InboxMessage`** (`inbox_messages` table) - RabbitMQ is
  at-least-once. Every saga consumer checks/writes an inbox row for
  `(consumer name, event id)` in the **same transaction** as the side
  effect it guards, so a redelivered event can't confirm/cancel/refund
  twice.
- **Integration event contracts** (`.../Infrastructure/Messaging/Contracts/*IntegrationEvent.cs`)
  - each consuming module defines its own local shape of the event it
  listens to, instead of referencing the producing module's domain
  event type. Same reasoning as everywhere else in this codebase: if
  Payments becomes its own service tomorrow, Reservations should not
  have had a compile-time dependency on it.

## Scope of this iteration

`Availability` (room holds) is deliberately **not** part of the saga
yet - see the `AvailabilityModule` note in the C4 diagram. Adding it is
a straightforward extension of the same pattern: a hold step before
`Reservation.Create()`, with its own compensating release, and its own
saga consumer reacting to `booking.reservation.cancelled` /
`payment.payment.failed`.

## Running it

The new tables are wired into `QuickStayDbContext`, and a hand-written
migration (`20260809120000_AddBookingSagaChoreography`) creates
`saga_states` and `inbox_messages`. Because this sandbox has no .NET SDK
to run `dotnet ef`, regenerate the migration metadata for real once you
have the SDK available, to be safe:

```bash
cd backend/src/QuickStay.Api
dotnet ef migrations add AddBookingSagaChoreography --force
```

`--force` lets EF overwrite the hand-written migration/designer files
with its own generated ones from the actual compiled model - safer than
trusting hand-typed EF metadata. If it comes back with zero diff (model
already matches), you're good to go as-is.

## Trying the compensation paths manually

```bash
# Happy path
POST /api/reservations                          -> Pending, saga: AwaitingPayment
POST /api/payments                               -> Pending
POST /api/payments/{paymentId}/complete          -> saga consumer confirms the reservation

# Payment failure (compensation #1)
POST /api/reservations
POST /api/payments
POST /api/payments/{paymentId}/fail              -> saga consumer cancels the reservation

# Cancel-after-paid (compensation #2)
POST /api/reservations
POST /api/payments
POST /api/payments/{paymentId}/complete
POST /api/reservations/{reservationId}/cancel    -> saga consumer refunds the payment

# Or trigger the refund directly, without going through the event round trip:
POST /api/payments/by-reservation/{reservationId}/refund
```
