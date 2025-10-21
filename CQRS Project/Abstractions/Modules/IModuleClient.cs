namespace Nodi.Shared.Abstractions.Modules;

public interface IModuleClient
{
    Task SendAsync(string path, object request, CancellationToken cancellationToken = default, IServiceProvider? serviceProvider = null);

    Task<TResult> SendAsync<TResult>(string path, object request, CancellationToken cancellationToken = default,
        IServiceProvider? serviceProvider = null)
        where TResult : class;

    Task PublishAsync(object message, IServiceProvider serviceProvider, CancellationToken cancellationToken = default);
}