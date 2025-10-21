namespace Nodi.Shared.Infrastructure.Modules;

public interface IModuleRegistry
{
    IEnumerable<ModuleBroadcastRegistration> GetBroadcastRegistrations(string key);
    ModuleRequestRegistration GetRequestRegistration(string path);
    void AddBroadcastAction(Type requestType, Func<object, IServiceProvider, CancellationToken, Task> action);

    void AddRequestAction(string path, Type requestType, Type responseType,
        Func<object, IServiceProvider, CancellationToken, Task<object>> action);
}