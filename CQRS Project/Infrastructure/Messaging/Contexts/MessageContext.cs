using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Infrastructure.Messaging.Contexts;

public class MessageContext(Guid messageId, IUserContext userContext) : IMessageContext
{
    public Guid MessageId { get; } = messageId;
    public IUserContext UserContext { get; } = userContext;
}