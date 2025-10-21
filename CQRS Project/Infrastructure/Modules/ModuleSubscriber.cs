using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Modules;

namespace Nodi.Shared.Infrastructure.Modules;

public sealed class ModuleSubscriber(IModuleRegistry moduleRegistry, IServiceProvider provider)
    : IModuleSubscriber
{
    private readonly bool _useSeparateScope = false;

    public IModuleSubscriber Subscribe<TRequest, TResponse>(string path,
        Func<TRequest, IServiceProvider, CancellationToken, Task<TResponse>> action)
        where TRequest : class where TResponse : class
    {
        moduleRegistry.AddRequestAction(path, typeof(TRequest), typeof(TResponse),
            async (request, serviceProvider, cancellationToken) =>
            {
                using var scope = provider.CreateScope();
                if (_useSeparateScope || serviceProvider is null)
                {
                    serviceProvider = scope.ServiceProvider;
                }
                
                return await action((TRequest) request, serviceProvider, cancellationToken);
            });

        return this;
    }
}