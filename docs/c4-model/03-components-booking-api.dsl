workspace "QuickStay - C4 L3 Components (.NET Monolith API)" {

    model {
        !identifiers hierarchical

        paymentProvider = softwareSystem "Payment Provider" "External gateway for payment authorization/capture/refunds."
        otaPlatform = softwareSystem "OTA / Travel Agency Platform" "External booking channels."
        notificationProvider = softwareSystem "Notification Provider" "External email/SMS/push provider."

        quickstay = softwareSystem "QuickStay Platform" "Hotel booking platform." {
            webApp = container "Web App" "Customer and staff web UI." "Next.js"

            bookingApi = container "Booking API" "Single JSON/HTTP API backend." ".NET Web API" {
                catalogModule = component "Catalog Module" "Hotels and room types management/read model." "ASP.NET Core Module"
                searchModule = component "Search Module" "Search orchestration using catalog + availability." "ASP.NET Core Module"
                availabilityModule = component "Availability Module" "Inventory by date and temporary hold checks." "ASP.NET Core Module"
                reservationsModule = component "Reservations Module" "Create/confirm/cancel reservations. Aggregate raises domain events. Also runs the Reservations saga consumer, compensates (cancels) on PaymentFailed." "ASP.NET Core Module"
                paymentsModule = component "Payments Module" "Payment processing and payment state. Aggregate raises events. Also runs the Payments saga consumer: compensates (refunds) a completed payment when its reservation is cancelled." "ASP.NET Core Module"
                sagaModule = component "Booking Saga (choreography)" "No central orchestrator. saga_states is a queryable tracker updated by both sides for observability; inbox_messages guards each consumer against RabbitMQ's at-least-once redelivery." "Shared Kernel"
                messagingModule = component "Messaging / Outbox Module" "Shared kernel: intercepts SaveChanges to write domain events into the outbox table (same transaction), then dispatches them to the broker." "Shared Kernel"
                notificationsModule = component "Notifications Module" "Consumes domain events from the broker and sends confirmation/change/reminder notifications." "ASP.NET Core Module"
                integrationsModule = component "Integrations Module" "OTA synchronization adapters/webhooks. Consumes booking domain events from the broker." "ASP.NET Core Module"
            }

            db = container "Database" "Transactional store, including the outbox, saga_states, and inbox_messages tables." "PostgreSQL"{
                tag "PostgreSQL"
            }

            messageBroker = container "Message Broker" "Topic exchange for domain events." "RabbitMQ" {
                tag "RabbitMQ"
            }

            webApp -> bookingApi.searchModule "Searches hotels"
            webApp -> bookingApi.availabilityModule "Checks availability"
            webApp -> bookingApi.reservationsModule "Creates/manages reservations"
            webApp -> bookingApi.paymentsModule "Executes payments"

            bookingApi.searchModule -> bookingApi.catalogModule "Reads hotels/room types"
            bookingApi.searchModule -> bookingApi.availabilityModule "Checks availability"

            bookingApi.reservationsModule -> bookingApi.availabilityModule "Places/releases holds (not yet implemented - future saga step)"
            bookingApi.reservationsModule -> bookingApi.messagingModule "Raises domain events on SaveChanges (in-process)"
            bookingApi.paymentsModule -> bookingApi.messagingModule "Raises domain events on SaveChanges (in-process)"

            bookingApi.messagingModule -> db "Writes outbox rows (same transaction as the aggregate change)"
            bookingApi.messagingModule -> messageBroker "Publishes pending outbox messages" "AMQP (topic exchange)"

            messageBroker -> bookingApi.notificationsModule "Delivers booking.*/payment.* events" "AMQP"
            messageBroker -> bookingApi.integrationsModule "Delivers booking.* events" "AMQP"

            messageBroker -> bookingApi.reservationsModule "Delivers payment.payment.completed/failed (saga consumer)" "AMQP"
            messageBroker -> bookingApi.paymentsModule "Delivers booking.reservation.cancelled (saga consumer)" "AMQP"

            bookingApi.reservationsModule -> bookingApi.sagaModule "Starts saga on create, updates on confirm/cancel; checks inbox before acting"
            bookingApi.paymentsModule -> bookingApi.sagaModule "Updates saga on refund; checks inbox before acting"
            bookingApi.sagaModule -> db "Reads/Writes saga_states and inbox_messages tables"

            bookingApi.catalogModule -> db "Reads/Writes catalog tables"
            bookingApi.availabilityModule -> db "Reads/Writes inventory tables"
            bookingApi.reservationsModule -> db "Reads/Writes reservation tables"
            bookingApi.paymentsModule -> db "Reads/Writes payment tables"
            bookingApi.notificationsModule -> db "Reads/Writes notification logs/templates"
            bookingApi.integrationsModule -> db "Reads/Writes sync state tables"


            bookingApi.paymentsModule -> paymentProvider "Calls payment API" "HTTPS"
            bookingApi.notificationsModule -> notificationProvider "Sends messages" "HTTPS"
            bookingApi.integrationsModule -> otaPlatform "Syncs OTA updates" "HTTPS/Webhook"
        }
    }

    views {
        component quickstay.bookingApi "BookingApiComponents" {
            include *
            autolayout lr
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