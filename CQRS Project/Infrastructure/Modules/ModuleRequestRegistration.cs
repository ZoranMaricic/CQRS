namespace Nodi.Shared.Infrastructure.Modules;

public class ModuleRequestRegistration(
    Type requestType,
    Type responseType,
    Func<object, IServiceProvider, CancellationToken, Task<object>> action)
{
    public Type RequestType { get; } = requestType;
    public Type ResponseType { get; } = responseType;
    public Func<object, IServiceProvider, CancellationToken, Task<object>> Action { get; } = action;
}