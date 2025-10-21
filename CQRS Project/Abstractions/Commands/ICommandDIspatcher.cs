namespace Nodi.Shared.Abstractions.Commands;

public interface ICommandDispatcher
{
    Task SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default,
        IServiceProvider? serviceProvider = null) where TCommand : class, ICommand;
    Task<TResult> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default,
        IServiceProvider? serviceProvider = null) where TCommand : class, ICommand<TResult>;
}