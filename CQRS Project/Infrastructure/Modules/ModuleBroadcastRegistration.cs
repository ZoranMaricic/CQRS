namespace Nodi.Shared.Infrastructure.Modules;

public sealed class ModuleBroadcastRegistration(
    Type receiverType,
    Func<object, IServiceProvider, CancellationToken, Task> action)
{
    public Type ReceiverType { get; } = receiverType;
    public Func<object, IServiceProvider, CancellationToken, Task> Action { get; } = action;
    public string Key => ReceiverType.Name;
}