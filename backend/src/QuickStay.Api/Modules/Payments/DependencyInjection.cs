using QuickStay.Api.Modules.Payments.Application.Interfaces;
using QuickStay.Api.Modules.Payments.Application.Services;
using QuickStay.Api.Modules.Payments.Domain.Interfaces;
using QuickStay.Api.Modules.Payments.Infrastructure.Messaging;
using QuickStay.Api.Modules.Payments.Infrastructure.Repositories;

namespace QuickStay.Api.Modules.Payments;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsModule(this IServiceCollection services)
    {
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentService, PaymentService>();

        // Saga participant: reacts to booking.reservation.cancelled (see PaymentsSagaConsumerService).
        services.AddHostedService<PaymentsSagaConsumerService>();
        
        return services;
    }
}
