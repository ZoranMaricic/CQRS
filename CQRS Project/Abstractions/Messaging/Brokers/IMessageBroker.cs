using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Abstractions.Messaging.Brokers;

public interface IMessageBroker
{
    Task PublishAsync(IMessage message, CancellationToken cancellationToken = default);
    Task PublishAsync(IMessage[] messages, CancellationToken cancellationToken = default);
}