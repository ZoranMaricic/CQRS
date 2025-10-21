namespace Nodi.Shared.Abstractions.Events;

public interface IEventDispatcher
{
    Task PublishAsync<TEvent>(TEvent @event, IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default) where TEvent : class, IEvent;
}