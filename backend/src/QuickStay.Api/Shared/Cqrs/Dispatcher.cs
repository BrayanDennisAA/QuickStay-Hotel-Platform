using Microsoft.Extensions.DependencyInjection;

namespace QuickStay.Api.Shared.Cqrs;

public class Dispatcher : IDispatcher
{
    private readonly IServiceProvider _provider;

    public Dispatcher(IServiceProvider provider)
    {
        _provider = provider;
    }

    public Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default) =>
        Invoke<TResult>(typeof(ICommandHandler<,>), command, ct);

    public Task<TResult> Send<TResult>(IQuery<TResult> query, CancellationToken ct = default) =>
        Invoke<TResult>(typeof(IQueryHandler<,>), query, ct);

    private Task<TResult> Invoke<TResult>(Type openHandlerType, object requestOrQuery, CancellationToken ct)
    {
        // e.g. ICommandHandler<CreateReservationCommand, ReservationDto>
        var handlerType = openHandlerType.MakeGenericType(requestOrQuery.GetType(), typeof(TResult));

        var handler = _provider.GetService(handlerType)
            ?? throw new InvalidOperationException(
                $"No handler registered for {requestOrQuery.GetType().Name}. " +
                $"Expected an {handlerType.Name} implementation registered in DI (see AddCqrs).");

        var method = handlerType.GetMethod("HandleAsync")!;

        return (Task<TResult>)method.Invoke(handler, [requestOrQuery, ct])!;
    }
}
