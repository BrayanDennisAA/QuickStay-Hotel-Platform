workspace "QuickStay - C4 L2 Containers" {

    model {
        !identifiers hierarchical

        traveler = person "Traveler" "Customer who searches, books, pays, and manages reservations."
        hotelStaff = person "Hotel Staff" "Front desk and operations staff."

        paymentProvider = softwareSystem "Payment Provider" "External gateway for payment authorization/capture/refunds."
        otaPlatform = softwareSystem "OTA / Travel Agency Platform" "External booking channels."
        notificationProvider = softwareSystem "Notification Provider" "External email/SMS/push provider."

        quickstay = softwareSystem "QuickStay Platform" "Hotel booking platform: API Gateway + two independently deployable .NET services + Next.js front." {
            webApp = container "Web App" "Customer and simple staff web UI. Talks ONLY to the gateway - no service address is ever hardcoded in the frontend." "Next.js (TS)"{
                tag "Web App"
            }
            apiGateway = container "API Gateway" "Single public entrypoint. Config-driven routing (YARP)." ".NET (YARP)"{
                tag "Gateway"
            }
            bookingApi = container "Booking API" "Hotels, availability, search, reservations. Raises domain events and writes them to a transactional outbox." ".NET Web API"{
                tag "Booking API"
            }
            db = container "Database" "Transactional data for hotels, inventory, reservations, the outbox, saga_states, and inbox_messages tables." "PostgreSQL"{
                tag "PostgreSQL"
            }
            paymentsApi = container "Payments API" "Independently deployable service. Payment processing/refunds; its own outbox and inbox; participates in the booking saga only via events." ".NET Web API"{
                tag "Booking API"
            }
            paymentsDb = container "Payments Database" "Physically separate database. Only paymentsApi reads/writes this - no other container has a connection string to it." "PostgreSQL"{
                tag "PostgreSQL"
            }
            messageBroker = container "Message Broker" "Topic exchange for domain events (booking.*, payment.*). The ONLY integration point between bookingApi and paymentsApi." "RabbitMQ"{
                tag "RabbitMQ"
            }
        }

        traveler -> quickstay.webApp "Uses"
        hotelStaff -> quickstay.webApp "Uses (staff mode basic)"

        quickstay.webApp -> quickstay.apiGateway "Calls API" "HTTPS/JSON"

        quickstay.apiGateway -> quickstay.bookingApi "Proxies /api/search, /api/availability, /api/reservations, everything else (catch-all)" "HTTP/JSON"
        quickstay.apiGateway -> quickstay.paymentsApi "Proxies /api/payments/**" "HTTP/JSON"

        quickstay.bookingApi -> quickstay.db "Reads/Writes"
        quickstay.paymentsApi -> quickstay.paymentsDb "Reads/Writes"

        quickstay.bookingApi -> quickstay.messageBroker "Publishes booking.* domain events (via outbox dispatcher)" "AMQP"
        quickstay.paymentsApi -> quickstay.messageBroker "Publishes payment.* domain events (via outbox dispatcher)" "AMQP"
        quickstay.messageBroker -> quickstay.bookingApi "Delivers events to Notifications and the Reservations saga consumer" "AMQP"
        quickstay.messageBroker -> quickstay.paymentsApi "Delivers booking.reservation.cancelled (saga consumer)" "AMQP"

        quickstay.bookingApi -> otaPlatform "Reservation/inventory sync"
        quickstay.bookingApi -> notificationProvider "Sends emails/SMS (triggered by consumed events)"
        quickstay.paymentsApi -> paymentProvider "Payment authorization/capture/refund"
    }

    views {
        container quickstay "Containers" {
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
                colour #1168bd
                stroke #1168bd
            }
            element "Web App" {
                shape WebBrowser
            }
            element "PostgreSQL" {
                shape Cylinder
            }
            element "RabbitMQ" {
                shape Pipe
            }
            element "Booking API" {
                shape Shell
            }
            element "Gateway" {
                shape Shell
                colour #d85a30
                stroke #d85a30
            }
            element "Person" {
                fontSize 22
                shape Person
            }
        }
    }
}