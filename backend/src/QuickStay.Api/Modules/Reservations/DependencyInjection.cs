using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Modules.Reservations.Infrastructure.Messaging;
using QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;
using QuickStay.Api.Modules.Reservations.Infrastructure.Repositories;

namespace QuickStay.Api.Modules.Reservations;

public static class DependencyInjection
{
    public static IServiceCollection AddReservationsModule(this IServiceCollection services)
    {
        // Write side
        services.AddScoped<IReservationRepository, ReservationRepository>();
        // Read side (CQRS): a separate store backing a separate,
        // denormalized table, kept in sync only via events (see
        // ReservationReadModelProjectionConsumer below). Command/Query
        // handlers themselves are registered by the AddCqrs() assembly
        // scan in Infrastructure/DependencyInjection.cs.
        services.AddScoped<IReservationReadModelStore, ReservationReadModelStore>();

        // Saga participant: reacts to payment.payment.completed/failed
        services.AddHostedService<ReservationsSagaConsumerService>();

        // Read-model projector: reacts to Reservations' own events to keep
        // reservation_read_models in sync (async, eventually consistent).
        services.AddHostedService<ReservationReadModelProjectionConsumer>();

        return services;
    }
}
