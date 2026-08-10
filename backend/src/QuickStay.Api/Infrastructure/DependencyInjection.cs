using Microsoft.EntityFrameworkCore;
using QuickStay.Api.Infrastructure.Persistence;
using QuickStay.Api.Shared.Inbox;
using QuickStay.Api.Shared.Sagas;

namespace QuickStay.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<QuickStayDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Shared-kernel saga plumbing (like the Outbox): both Reservations
        // and Payments saga consumers depend on these, so they're wired
        // once here rather than per-module.
        services.AddScoped<IInboxStore, InboxStore>();
        services.AddScoped<IBookingSagaStateStore, BookingSagaStateStore>();


        return services;
    }

}
