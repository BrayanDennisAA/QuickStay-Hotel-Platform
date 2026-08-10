workspace "QuickStay - C4 L3 Components (Payments API)" {

    model {
        !identifiers hierarchical

        paymentProvider = softwareSystem "Payment Provider" "External gateway for payment authorization/capture/refunds."
        bookingApi = softwareSystem "Booking API" "Separate service - see 03-components-booking-api.dsl. Reached only via the message broker, never in-process."

        quickstay = softwareSystem "QuickStay Platform" "Hotel booking platform." {
            paymentsApi = container "Payments API" "Independently deployable service." ".NET Web API" {
                paymentModule = component "Payment Module" "Create/complete/fail/refund payments. Aggregate raises domain events (PaymentCompleted/Failed/Refunded)." "ASP.NET Core Module"
                sagaConsumerModule = component "Payments Saga Consumer" "Reacts to booking.reservation.cancelled: refunds the payment if it was already completed. Checks the inbox before acting (idempotency)." "ASP.NET Core Module"
                messagingModule = component "Messaging / Outbox Module" "Own copy of the outbox pattern (BuildingBlocks, not shared with Booking API): intercepts SaveChanges to write domain events into this service's outbox table, then dispatches them to the broker." "Shared Kernel"
                inboxModule = component "Inbox Module" "Own copy of the inbox pattern - guards the saga consumer against RabbitMQ's at-least-once redelivery." "Shared Kernel"
            }

            paymentsDb = container "Payments Database" "Physically separate PostgreSQL instance: payments, outbox_messages, inbox_messages tables." "PostgreSQL"{
                tag "PostgreSQL"
            }

            messageBroker = container "Message Broker" "Topic exchange for domain events. The only integration point with Booking API." "RabbitMQ" {
                tag "RabbitMQ"
            }

            paymentsApi.paymentModule -> paymentsApi.messagingModule "Raises domain events on SaveChanges (in-process)"
            paymentsApi.messagingModule -> paymentsDb "Writes outbox rows (same transaction as the aggregate change)"
            paymentsApi.messagingModule -> messageBroker "Publishes pending outbox messages" "AMQP (topic exchange)"

            messageBroker -> paymentsApi.sagaConsumerModule "Delivers booking.reservation.cancelled" "AMQP"
            paymentsApi.sagaConsumerModule -> paymentsApi.inboxModule "Checks/marks event as processed before refunding"
            paymentsApi.sagaConsumerModule -> paymentsApi.paymentModule "Calls Refund() on the matching payment"
            paymentsApi.inboxModule -> paymentsDb "Reads/Writes inbox_messages table"

            paymentsApi.paymentModule -> paymentsDb "Reads/Writes payments table"
            paymentsApi.paymentModule -> paymentProvider "Calls payment API" "HTTPS"

            messageBroker -> bookingApi "payment.payment.completed/failed/refunded consumed by Booking API's saga + notifications" "AMQP"
        }
    }

    views {
        component quickstay.paymentsApi "PaymentsApiComponents" {
            include *
        }
        styles {
            relationship "Relationship" {
                thickness 4
                width 300
            }
            element "Element" {
                shape RoundedBox
                strokeWidth 7
            }
            element "PostgreSQL" {
                shape Cylinder
            }
            element "RabbitMQ" {
                shape Pipe
            }
            element "Component" {
                shape Component
                fontSize 21
            }
            element "Shared Kernel" {
                shape Hexagon
            }
        }
        theme default
    }
}