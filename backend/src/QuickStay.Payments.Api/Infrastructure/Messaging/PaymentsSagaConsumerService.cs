using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using QuickStay.Payments.Api.BuildingBlocks.Inbox;
using QuickStay.Payments.Api.BuildingBlocks.Messaging;
using QuickStay.Payments.Api.Domain.Enums;
using QuickStay.Payments.Api.Domain.Interfaces;
using QuickStay.Payments.Api.Infrastructure.Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace QuickStay.Payments.Api.Infrastructure.Messaging;

/// <summary>
/// Choreographed saga participant on the Payments side. The only thing it
/// reacts to is a reservation getting cancelled: if that reservation had
/// already been paid, the payment must be refunded (compensating
/// transaction).
///
/// NOTE on what changed when this became its own service: it used to also
/// update a shared `saga_states` observability row via IBookingSagaStateStore,
/// in the SAME transaction as the refund - that only worked because
/// Payments and Reservations shared one database. That direct cross-context
/// write was a hidden coupling; it's gone now. saga_states stays owned by
/// Reservations, which learns about the refund the same way any other
/// service would - by consuming the PaymentRefunded event this service
/// already publishes (see the monolith's ReservationsSagaConsumerService).
/// </summary>
public class PaymentsSagaConsumerService : BackgroundService
{
    private const string ConsumerName = "payments-saga";
    private const string QueueName = "payments.saga.q";
    private const string ReservationCancelledRoutingKey = "booking.reservation.cancelled";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionProvider _connectionProvider;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<PaymentsSagaConsumerService> _logger;

    public PaymentsSagaConsumerService(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionProvider connectionProvider,
        IOptions<RabbitMqOptions> options,
        ILogger<PaymentsSagaConsumerService> logger)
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

        await channel.QueueBindAsync(QueueName, _options.Exchange, ReservationCancelledRoutingKey, cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = Encoding.UTF8.GetString(ea.Body.ToArray());

            try
            {
                await HandleReservationCancelledAsync(body, stoppingToken);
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

    private async Task HandleReservationCancelledAsync(string body, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ReservationCancelledIntegrationEvent>(body)
            ?? throw new InvalidOperationException("Malformed ReservationCancelled payload.");

        using var scope = _scopeFactory.CreateScope();
        var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
        var payments = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();

        var isNew = await inbox.TryMarkNewAsync(ConsumerName, evt.EventId, ct);
        if (!isNew)
        {
            _logger.LogInformation("[PaymentsSaga] ReservationCancelled {EventId} already processed, skipping.", evt.EventId);
            return;
        }

        var payment = await payments.GetByReservationIdAsync(evt.ReservationId, ct);

        if (payment is null)
        {
            _logger.LogInformation("[PaymentsSaga] No payment found for cancelled reservation {ReservationId}, nothing to refund.", evt.ReservationId);
        }
        else if (payment.Status == PaymentStatus.Completed)
        {
            payment.Refund($"Reservation {evt.ReservationId} cancelled: {evt.Reason}");
        }
        else
        {
            _logger.LogInformation(
                "[PaymentsSaga] Payment {PaymentId} for reservation {ReservationId} is in status {Status}, nothing to refund.",
                payment.Id, evt.ReservationId, payment.Status);
        }

        // Single SaveChanges: payment state change (+ PaymentRefunded into
        // the outbox) and the inbox row commit atomically, in THIS
        // service's own database.
        await payments.SaveChangesAsync(ct);
    }
}
