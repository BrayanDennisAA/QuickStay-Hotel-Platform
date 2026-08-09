using QuickStay.Api.Modules.Notifications.Infrastructure.Messaging;

namespace QuickStay.Api.Modules.Notifications;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddHostedService<NotificationsConsumerService>();
        return services;
    }
}
