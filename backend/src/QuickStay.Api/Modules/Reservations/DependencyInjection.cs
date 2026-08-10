using QuickStay.Api.Modules.Reservations.Application.Interfaces;
using QuickStay.Api.Modules.Reservations.Application.Services;
using QuickStay.Api.Modules.Reservations.Domain.Interfaces;
using QuickStay.Api.Modules.Reservations.Infrastructure.Messaging;
using QuickStay.Api.Modules.Reservations.Infrastructure.Repositories;

namespace QuickStay.Api.Modules.Reservations;

public static class DependencyInjection
{
    public static IServiceCollection AddReservationsModule(this IServiceCollection services)
    {
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IReservationService, ReservationService>();

        // Saga participant: reacts to payment.payment.completed/failed
        services.AddHostedService<ReservationsSagaConsumerService>();
        
        return services;
    }
}
