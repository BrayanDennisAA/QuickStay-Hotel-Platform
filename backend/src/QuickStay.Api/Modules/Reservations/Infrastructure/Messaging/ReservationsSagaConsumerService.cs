using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;
using QuickStay.Api.Shared.Inbox;
using QuickStay.Api.Shared.Messaging;
using QuickStay.Api.Shared.Sagas;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging;

/// <summary>
/// Choreographed saga participant on the Reservations side. Owns its own
/// durable queue bound to the payment outcome routing keys, same pattern
/// as NotificationsConsumerService - if Payments and Reservations ever
/// become separate services, this consumer (and its queue) travels with
/// Reservations unchanged.
///
/// booking.reservation.created -&gt; (Payments reacts on its own, see
/// PaymentsSagaConsumerService) -&gt; payment.payment.completed/failed
/// -&gt; THIS consumer confirms or cancels (compensates) the reservation.
/// </summary>
public class ReservationsSagaConsumerService : BackgroundService
{
    private const string ConsumerName = "reservations-saga";
    private const string QueueName = "reservations.saga.q";

    private static readonly string[] RoutingKeys =
    {
        "payment.payment.completed",
        "payment.payment.failed"
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionProvider _connectionProvider;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<ReservationsSagaConsumerService> _logger;

    public ReservationsSagaConsumerService(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionProvider connectionProvider,
        IOptions<RabbitMqOptions> options,
        ILogger<ReservationsSagaConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _connectionProvider = connectionProvider;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await _connectionProvider.GetConnectionAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        foreach (var routingKey in RoutingKeys)
        {
            await channel.QueueBindAsync(QueueName, _options.Exchange, routingKey, cancellationToken: stoppingToken);
        }

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = Encoding.UTF8.GetString(ea.Body.ToArray());

            try
            {
                switch (ea.RoutingKey)
                {
                    case "payment.payment.completed":
                        await HandlePaymentCompletedAsync(body, stoppingToken);
                        break;
                    case "payment.payment.failed":
                        await HandlePaymentFailedAsync(body, stoppingToken);
                        break;
                }

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process saga event for {RoutingKey}", ea.RoutingKey);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandlePaymentCompletedAsync(string body, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<PaymentCompletedIntegrationEvent>(body)
            ?? throw new InvalidOperationException("Malformed PaymentCompleted payload.");

        using var scope = _scopeFactory.CreateScope();
        var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
        var sagaState = scope.ServiceProvider.GetRequiredService<IBookingSagaStateStore>();
        var reservations = scope.ServiceProvider.GetRequiredService<IReservationRepository>();

        // Idempotency: RabbitMQ redelivers on nack/crash. Without this guard
        // a redelivered PaymentCompleted would try to Confirm() an
        // already-Confirmed reservation - see the InvalidOperationException
        // guard below for the belt-and-suspenders case where it slips through.
        var isNew = await inbox.TryMarkNewAsync(ConsumerName, evt.EventId, ct);
        if (!isNew)
        {
            _logger.LogInformation("[ReservationsSaga] PaymentCompleted {EventId} already processed, skipping.", evt.EventId);
            return;
        }

        var reservation = await reservations.GetByIdAsync(evt.ReservationId, ct);
        if (reservation is null)
        {
            _logger.LogWarning("[ReservationsSaga] Reservation {ReservationId} not found for PaymentCompleted {EventId}.", evt.ReservationId, evt.EventId);
        }
        else if (reservation.Status == Domain.Enums.ReservationStatus.Pending)
        {
            reservation.Confirm();
            await sagaState.MarkConfirmedAsync(evt.ReservationId, evt.PaymentId, evt.CurrencyCode, ct);
        }
        else
        {
            _logger.LogInformation(
                "[ReservationsSaga] Reservation {ReservationId} already in status {Status}, not confirming again.",
                evt.ReservationId, reservation.Status);
        }

        // Single SaveChanges: reservation state change (+ ReservationConfirmed
        // into the outbox), inbox row, and saga_state update commit atomically.
        await reservations.SaveChangesAsync(ct);
    }

    private async Task HandlePaymentFailedAsync(string body, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<PaymentFailedIntegrationEvent>(body)
            ?? throw new InvalidOperationException("Malformed PaymentFailed payload.");

        using var scope = _scopeFactory.CreateScope();
        var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
        var sagaState = scope.ServiceProvider.GetRequiredService<IBookingSagaStateStore>();
        var reservations = scope.ServiceProvider.GetRequiredService<IReservationRepository>();

        var isNew = await inbox.TryMarkNewAsync(ConsumerName, evt.EventId, ct);
        if (!isNew)
        {
            _logger.LogInformation("[ReservationsSaga] PaymentFailed {EventId} already processed, skipping.", evt.EventId);
            return;
        }

        var reservation = await reservations.GetByIdAsync(evt.ReservationId, ct);
        if (reservation is null)
        {
            _logger.LogWarning("[ReservationsSaga] Reservation {ReservationId} not found for PaymentFailed {EventId}.", evt.ReservationId, evt.EventId);
        }
        else if (reservation.Status == Domain.Enums.ReservationStatus.Pending)
        {
            // Compensation: the reservation was tentatively created, but its
            // payment didn't go through, so undo it.
            reservation.Cancel($"Payment failed: {evt.Reason}");
            await sagaState.MarkPaymentFailedAsync(evt.ReservationId, evt.PaymentId, evt.CurrencyCode, evt.Reason, ct);
        }
        else
        {
            _logger.LogInformation(
                "[ReservationsSaga] Reservation {ReservationId} already in status {Status}, not cancelling again.",
                evt.ReservationId, reservation.Status);
        }

        await reservations.SaveChangesAsync(ct);
    }
}
