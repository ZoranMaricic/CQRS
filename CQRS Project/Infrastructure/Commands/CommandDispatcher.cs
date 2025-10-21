using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Commands;

namespace Nodi.Shared.Infrastructure.Commands;

public sealed class CommandDispatcher(IServiceProvider provider) : ICommandDispatcher
{
    public async Task SendAsync<TCommand>(TCommand? command, CancellationToken cancellationToken = default, IServiceProvider? serviceProvider = null) where TCommand : class, ICommand
    {
        if (command is null)
        {
            return;
        }

        using var scope = provider.CreateScope();
        serviceProvider ??= scope.ServiceProvider;
        
        var handler = serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();
        await handler.HandleAsync(command, cancellationToken);
    }

    public async Task<TResult> SendAsync<TCommand, TResult>(TCommand? command, CancellationToken cancellationToken = default,
        IServiceProvider? serviceProvider = null) where TCommand : class, ICommand<TResult>
    {
        if (command is null)
        {
            throw new ArgumentNullException(nameof(command));
        }

        using var scope = provider.CreateScope();
        serviceProvider ??= scope.ServiceProvider;
        
        var handler = serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>();
        return await handler.HandleAsync(command, cancellationToken);
    }
}