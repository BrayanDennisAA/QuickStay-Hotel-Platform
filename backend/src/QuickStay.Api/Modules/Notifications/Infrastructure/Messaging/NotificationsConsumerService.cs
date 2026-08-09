using System.Text;
using Microsoft.Extensions.Options;
using QuickStay.Api.Shared.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace QuickStay.Api.Modules.Notifications.Infrastructure.Messaging;

/// <summary>
/// Declares its OWN durable queue bound to the routing keys it cares
/// about, and consumes with manual ack. If this ever needs to scale
/// independently of the monolith, this class (plus its queue) is
/// literally the seed of a standalone Notifications service - it already
/// only talks to the exchange, never to another module's code directly.
/// </summary>
public class NotificationsConsumerService : BackgroundService
{
    private const string QueueName = "notifications.q";

    private static readonly string[] RoutingKeys =
    {
        "booking.reservation.created",
        "booking.reservation.confirmed",
        "booking.reservation.cancelled",
        "payment.payment.completed",
        "payment.payment.failed"
    };

    private readonly RabbitMqConnectionProvider _connectionProvider;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<NotificationsConsumerService> _logger;

    public NotificationsConsumerService(
        RabbitMqConnectionProvider connectionProvider,
        IOptions<RabbitMqOptions> options,
        ILogger<NotificationsConsumerService> logger)
    {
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

        // Fair dispatch: don't hand this consumer a new message until it acks the previous one.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = Encoding.UTF8.GetString(ea.Body.ToArray());

            try
            {
                // TODO: idempotency check against a processed_events table keyed by
                // ea.BasicProperties.MessageId before actually sending anything -
                // RabbitMQ gives at-least-once delivery, this handler can be re-invoked.
                _logger.LogInformation(
                    "[Notifications] {RoutingKey} ({EventType}) -> simulating send: {Payload}",
                    ea.RoutingKey,
                    ea.BasicProperties.Type,
                    body);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process notification for {RoutingKey}", ea.RoutingKey);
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
}
