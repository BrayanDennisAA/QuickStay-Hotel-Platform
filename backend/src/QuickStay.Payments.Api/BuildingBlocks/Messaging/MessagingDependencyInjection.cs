namespace QuickStay.Payments.Api.BuildingBlocks.Messaging;

public static class MessagingDependencyInjection
{
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddSingleton<RabbitMqConnectionProvider>();
        services.AddHostedService<OutboxDispatcherService>();
        return services;
    }
}
