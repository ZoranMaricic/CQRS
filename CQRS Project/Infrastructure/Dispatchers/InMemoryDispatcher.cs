using Nodi.Shared.Abstractions.Commands;
using Nodi.Shared.Abstractions.Dispatcher;
using Nodi.Shared.Abstractions.Events;
using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Infrastructure.Dispatchers;

public class InMemoryDispatcher(
    ICommandDispatcher commandDispatcher,
    IEventDispatcher eventDispatcher,
    IQueryDispatcher queryDispatcher)
    : IDispatcher
{

    public Task SendAsync<T>(T command, CancellationToken cancellationToken = default) where T : class, ICommand
        => commandDispatcher.SendAsync(command, cancellationToken);

    public Task PublishAsync<T>(T @event, IServiceProvider serviceProvider, CancellationToken cancellationToken = default) where T : class, IEvent
        => eventDispatcher.PublishAsync(@event, default, cancellationToken);

    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
        => queryDispatcher.QueryAsync(query, cancellationToken);
}