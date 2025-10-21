using Nodi.Shared.Abstractions.Contexts;

namespace Nodi.Shared.Abstractions.Messaging.Contexts;

public interface IMessageContext
{
    public Guid MessageId { get; }
    public IUserContext UserContext { get; }
}