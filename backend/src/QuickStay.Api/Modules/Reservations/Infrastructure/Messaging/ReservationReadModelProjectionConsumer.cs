using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Infrastructure.Messaging.Contracts;
using QuickStay.Api.Shared.Inbox;
using QuickStay.Api.Shared.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace QuickStay.Api.Modules.Reservations.Infrastructure.Messaging;

/// <summary>
/// The Q in CQRS for Reservations: keeps <c>reservation_read_models</c>
/// (see IReservationReadModelStore) eventually consistent with the
/// write-side <c>Reservation</c> aggregate, purely by reacting to its own
/// domain events off the broker - same outbox/broker infrastructure the
/// saga already uses, just consumed by a second, independent reader.
///
/// This is deliberately a SEPARATE consumer/queue from
/// ReservationsSagaConsumerService: the saga reacts to Payments' events
/// to drive the write side (confirm/cancel), this one only reacts to
/// Reservations' own events to keep the read side in sync. Two different
/// responsibilities, two different failure domains - one lagging behind
/// (e.g. this queue backing up under read load) never blocks the other.
///
/// Deserializes into local ProjectionEvent contracts, not the domain
/// event types directly - see ReservationCreatedProjectionEvent for why.
/// </summary>
public class ReservationReadModelProjectionConsumer : BackgroundService
{
    private const string ConsumerName = "reservations-read-model";
    private const string QueueName = "reservations.read-model.q";

    private static readonly string[] RoutingKeys =
    {
        "booking.reservation.created",
        "booking.reservation.confirmed",
        "booking.reservation.cancelled"
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionProvider _connectionProvider;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<ReservationReadModelProjectionConsumer> _logger;

    public ReservationReadModelProjectionConsumer(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionProvider connectionProvider,
        IOptions<RabbitMqOptions> options,
        ILogger<ReservationReadModelProjectionConsumer> logger)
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

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 20, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = Encoding.UTF8.GetString(ea.Body.ToArray());

            try
            {
                switch (ea.RoutingKey)
                {
                    case "booking.reservation.created":
                        await HandleCreatedAsync(body, stoppingToken);
                        break;
                    case "booking.reservation.confirmed":
                        await HandleConfirmedAsync(body, stoppingToken);
                        break;
                    case "booking.reservation.cancelled":
                        await HandleCancelledAsync(body, stoppingToken);
                        break;
                }

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to project read model for {RoutingKey}", ea.RoutingKey);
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

    private async Task HandleCreatedAsync(string body, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ReservationCreatedProjectionEvent>(body)
            ?? throw new InvalidOperationException("Malformed ReservationCreated payload.");

        using var scope = _scopeFactory.CreateScope();
        var (isNew, readModel) = await CheckInboxAsync(scope, evt.EventId, ct);
        if (!isNew) return;

        await readModel.ApplyCreatedAsync(
            evt.ReservationId, evt.HotelId, evt.RoomTypeId, evt.UserId,
            evt.CheckInDate, evt.CheckOutDate, evt.Guests, evt.TotalAmount, ct);

        await SaveAsync(scope, ct);
    }

    private async Task HandleConfirmedAsync(string body, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ReservationConfirmedProjectionEvent>(body)
            ?? throw new InvalidOperationException("Malformed ReservationConfirmed payload.");

        using var scope = _scopeFactory.CreateScope();
        var (isNew, readModel) = await CheckInboxAsync(scope, evt.EventId, ct);
        if (!isNew) return;

        await readModel.ApplyConfirmedAsync(evt.ReservationId, ct);

        await SaveAsync(scope, ct);
    }

    private async Task HandleCancelledAsync(string body, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ReservationCancelledProjectionEvent>(body)
            ?? throw new InvalidOperationException("Malformed ReservationCancelled payload.");

        using var scope = _scopeFactory.CreateScope();
        var (isNew, readModel) = await CheckInboxAsync(scope, evt.EventId, ct);
        if (!isNew) return;

        await readModel.ApplyCancelledAsync(evt.ReservationId, evt.Reason, ct);

        await SaveAsync(scope, ct);
    }

    private async Task<(bool IsNew, IReservationReadModelStore ReadModel)> CheckInboxAsync(
        IServiceScope scope, Guid eventId, CancellationToken ct)
    {
        var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
        var readModel = scope.ServiceProvider.GetRequiredService<IReservationReadModelStore>();

        var isNew = await inbox.TryMarkNewAsync(ConsumerName, eventId, ct);
        if (!isNew)
        {
            _logger.LogInformation("[ReservationReadModel] Event {EventId} already projected, skipping.", eventId);
        }

        return (isNew, readModel);
    }

    // Persists whatever the handler staged on this scope's DbContext -
    // the read model row and the inbox row commit together, same pattern
    // as the saga consumers.
    private static Task SaveAsync(IServiceScope scope, CancellationToken ct)
    {
        var db = scope.ServiceProvider.GetRequiredService<QuickStay.Api.Infrastructure.Persistence.QuickStayDbContext>();
        return db.SaveChangesAsync(ct);
    }
}
