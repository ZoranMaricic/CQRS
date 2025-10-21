using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Abstractions.Commands;

public interface ICommand : IMessage
{
}

public interface ICommand<TResult> : IMessage
{
}