using Nodi.Shared.Abstractions.Commands;
using Nodi.Shared.Abstractions.Events;
using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Abstractions.Dispatcher;

public interface IDispatcher
{
    Task SendAsync<T>(T command, CancellationToken cancellationToken = default) where T : class, ICommand;
    Task PublishAsync<T>(T @event, IServiceProvider serviceProvider, CancellationToken cancellationToken = default) where T : class, IEvent;
    Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default);
}