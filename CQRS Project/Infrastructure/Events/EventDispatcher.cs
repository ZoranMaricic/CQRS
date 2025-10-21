using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Events;

namespace Nodi.Shared.Infrastructure.Events;

public sealed class EventDispatcher : IEventDispatcher
{
    public async Task PublishAsync<TEvent>(TEvent @event, IServiceProvider serviceProvider, CancellationToken cancellationToken = default) where TEvent : class, IEvent
    {
        var handlers = serviceProvider.GetServices<IEventHandler<TEvent>>();
        var tasks = handlers.Select(x => x.HandleAsync(@event, cancellationToken));
        await Task.WhenAll(tasks);
    }
}