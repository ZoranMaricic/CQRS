using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Abstractions.Messaging.Dispatchers;

public record MessageEnvelope(IMessage Message, IMessageContext MessageContext);