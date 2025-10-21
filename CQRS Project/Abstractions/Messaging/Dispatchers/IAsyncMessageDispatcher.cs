using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Abstractions.Messaging.Dispatchers;

public interface IAsyncMessageDispatcher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class, IMessage;
}