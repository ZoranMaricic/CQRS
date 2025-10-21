using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Abstractions.Messaging.Outbox;

public interface IOutboxBroker
{
    bool Enabled { get; }
    Task SendAsync(params IMessage[] messages);
}