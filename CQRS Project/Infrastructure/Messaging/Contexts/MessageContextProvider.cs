using Microsoft.Extensions.Caching.Memory;
using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Infrastructure.Messaging.Contexts;

public class MessageContextProvider(IMemoryCache cache) : IMessageContextProvider
{
    public IMessageContext Get(IMessage message) => cache.Get<IMessageContext>(message);
}