workspace "QuickStay - C4 L3 Components (Booking API)" {

    model {
        !identifiers hierarchical

        otaPlatform = softwareSystem "OTA / Travel Agency Platform" "External booking channels."
        notificationProvider = softwareSystem "Notification Provider" "External email/SMS/push provider."
        paymentsApi = softwareSystem "Payments API" "Separate service - see 03-components-payments-api.dsl. Reached only via the message broker, never in-process."

        quickstay = softwareSystem "QuickStay Platform" "Hotel booking platform." {
            webApp = container "Web App" "Customer and staff web UI." "Next.js"

            bookingApi = container "Booking API" "Hotels, availability, search, reservations." ".NET Web API" {
                catalogModule = component "Catalog Module" "Hotels and room types management/read model." "ASP.NET Core Module"
                searchModule = component "Search Module" "Search orchestration using catalog + availability." "ASP.NET Core Module"
                availabilityModule = component "Availability Module" "Inventory by date and temporary hold checks." "ASP.NET Core Module"
                reservationsModule = component "Reservations Module (write side)" "CQRS commands: Create/Confirm/Cancel, dispatched via IDispatcher. Aggregate raises domain events. Also runs the Reservations saga consumer, reacting to remote payment.* events." "ASP.NET Core Module"
                reservationsReadModule = component "Reservations Read Model (CQRS query side)" "reservation_read_models. Kept eventually consistent by its own consumer reacting to booking.reservation.* events - never reads the write-side reservations table." "ASP.NET Core Module"
                sagaModule = component "Booking Saga (choreography)" "saga_states is a queryable tracker for observability, updated only from THIS service's, inbox_messages guards against RabbitMQ's at-least-once redelivery." "Shared Kernel"
                messagingModule = component "Messaging / Outbox Module" "Shared kernel: intercepts SaveChanges to write domain events into the outbox table (same transaction), then dispatches them to the broker." "Shared Kernel"
                notificationsModule = component "Notifications Module" "Consumes domain events from the broker and sends confirmation/change/reminder notifications." "ASP.NET Core Module"
                integrationsModule = component "Integrations Module" "OTA synchronization adapters/webhooks. Consumes booking domain events from the broker." "ASP.NET Core Module"
            }

            db = container "Database" "Transactional store, including the outbox, saga_states, inbox_messages, and reservation_read_models tables." "PostgreSQL"{
                tag "PostgreSQL"
            }

            messageBroker = container "Message Broker" "Topic exchange for domain events." "RabbitMQ" {
                tag "RabbitMQ"
            }

            webApp -> bookingApi.searchModule "Searches hotels"
            webApp -> bookingApi.availabilityModule "Checks availability"
            webApp -> bookingApi.reservationsModule "Creates/confirms/cancels reservations (commands)"
            webApp -> bookingApi.reservationsReadModule "Views a reservation / lists a user's reservations (queries)"

            bookingApi.searchModule -> bookingApi.catalogModule "Reads hotels/room types"
            bookingApi.searchModule -> bookingApi.availabilityModule "Checks availability"

            bookingApi.reservationsModule -> bookingApi.availabilityModule "Places/releases holds (not yet implemented - future saga step)"
            bookingApi.reservationsModule -> bookingApi.messagingModule "Raises domain events on SaveChanges (in-process)"

            bookingApi.messagingModule -> db "Writes outbox rows (same transaction as the aggregate change)"
            bookingApi.messagingModule -> messageBroker "Publishes pending outbox messages" "AMQP (topic exchange)"

            messageBroker -> bookingApi.notificationsModule "Delivers booking.*/payment.* events" "AMQP"
            messageBroker -> bookingApi.integrationsModule "Delivers booking.* events" "AMQP"
            messageBroker -> bookingApi.reservationsModule "Delivers payment.payment.completed/failed/refunded (saga consumer)" "AMQP"
            messageBroker -> bookingApi.reservationsReadModule "Delivers booking.reservation.created/confirmed/cancelled (read-model projector)" "AMQP"

            bookingApi.reservationsModule -> bookingApi.sagaModule "Starts saga on create; updates on confirm/cancel/refund; checks inbox before acting"
            bookingApi.sagaModule -> db "Reads/Writes saga_states and inbox_messages tables"

            bookingApi.catalogModule -> db "Reads/Writes catalog tables"
            bookingApi.availabilityModule -> db "Reads/Writes inventory tables"
            bookingApi.reservationsModule -> db "Reads/Writes reservations table (write model)"
            bookingApi.reservationsReadModule -> db "Reads/Writes reservation_read_models table (read model) + inbox_messages"
            bookingApi.notificationsModule -> db "Reads/Writes notification logs/templates"
            bookingApi.integrationsModule -> db "Reads/Writes sync state tables"

            bookingApi.notificationsModule -> notificationProvider "Sends messages" "HTTPS"
            bookingApi.integrationsModule -> otaPlatform "Syncs OTA updates" "HTTPS/Webhook"

            messageBroker -> paymentsApi "booking.reservation.cancelled published here, consumed by Payments API's own saga consumer" "AMQP"
            paymentsApi -> messageBroker "payment.* events published here, consumed by reservationsModule/notificationsModule above" "AMQP"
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