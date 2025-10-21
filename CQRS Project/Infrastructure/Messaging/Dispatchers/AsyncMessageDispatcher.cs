using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Messaging.Dispatchers;

namespace Nodi.Shared.Infrastructure.Messaging.Dispatchers;

public sealed class AsyncMessageDispatcher(IMessageChannel channel, IMessageContextProvider messageContextProvider)
    : IAsyncMessageDispatcher
{
    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
        where T : class, IMessage
    {
        var messageContext = messageContextProvider.Get(message);
        await channel.Writer.WriteAsync(new MessageEnvelope(message, messageContext), cancellationToken);
    }
}