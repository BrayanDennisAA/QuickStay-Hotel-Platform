using System.Reflection;

namespace QuickStay.Api.Shared.Cqrs;

public static class CqrsDependencyInjection
{
    /// <summary>
    /// Registers IDispatcher and every ICommandHandler&lt;,&gt;/IQueryHandler&lt;,&gt;
    /// implementation found in the given assemblies. One handler class per
    /// use case is expected - if two handlers implement the same closed
    /// interface, whichever was scanned last wins, so keep it 1:1.
    /// </summary>
    public static IServiceCollection AddCqrs(this IServiceCollection services, params Assembly[] assemblies)
    {
        services.AddScoped<IDispatcher, Dispatcher>();

        var openHandlerTypes = new[] { typeof(ICommandHandler<,>), typeof(IQueryHandler<,>) };

        foreach (var assembly in assemblies)
        {
            var candidateTypes = assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false });

            foreach (var type in candidateTypes)
            {
                foreach (var @interface in type.GetInterfaces())
                {
                    if (!@interface.IsGenericType) continue;
                    if (!openHandlerTypes.Contains(@interface.GetGenericTypeDefinition())) continue;

                    services.AddScoped(@interface, type);
                }
            }
        }

        return services;
    }
}
