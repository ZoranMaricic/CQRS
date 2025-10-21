using System.Collections.Concurrent;
using System.Reflection;
using System.Windows.Input;
using Nodi.Shared.Abstractions.Messaging;
using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Modules;
using Nodi.Shared.Infrastructure.Messaging.Contexts;

namespace Nodi.Shared.Infrastructure.Modules;

public  sealed class ModuleClient(
    IModuleRegistry moduleRegistry,
    IModuleSerializer moduleSerializer,
    IMessageContextRegistry messageContextRegistry,
    IMessageContextProvider messageContextProvider)
    : IModuleClient
{
    private readonly ConcurrentDictionary<Type, MessageAttribute> _messages = new();
    private readonly bool _useLocalContracts = false;

    public Task SendAsync(string path, object request, CancellationToken cancellationToken = default, IServiceProvider serviceProvider = null)
        => SendAsync<object>(path, request, cancellationToken, serviceProvider);

    public async Task<TResult> SendAsync<TResult>(string path, object request,
        CancellationToken cancellationToken = default, IServiceProvider serviceProvider = null) where TResult : class
    {
        var registration = moduleRegistry.GetRequestRegistration(path);
        if (registration is null)
        {
            throw new InvalidOperationException($"No action has been defined for path: '{path}'.");
        }
        
        var receiverRequest = TranslateType(request, registration.RequestType);
        var result = await registration.Action(receiverRequest, serviceProvider, cancellationToken);

        return result is null ? null : TranslateType<TResult>(result);
    }

    public async Task PublishAsync(object message, IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var module = message.GetModuleName();
        var key = message.GetType().Name;
        var registrations = moduleRegistry
            .GetBroadcastRegistrations(key);

        if (_useLocalContracts)
        {
            registrations = registrations.Where(r => r.ReceiverType != message.GetType());
        }

        var tasks = new List<Task>();

        foreach (var registration in registrations)
        {
            if (!_messages.TryGetValue(registration.ReceiverType, out var messageAttribute))
            {
                messageAttribute = registration.ReceiverType.GetCustomAttribute<MessageAttribute>();
                if (message is ICommand)
                {
                    messageAttribute = message.GetType().GetCustomAttribute<MessageAttribute>();
                    module = registration.ReceiverType.GetModuleName();
                }

                if (messageAttribute is not null)
                {
                    _messages.TryAdd(registration.ReceiverType, messageAttribute);
                }
            }

            if (messageAttribute is not null && !string.IsNullOrWhiteSpace(messageAttribute.Module) &&
                (!messageAttribute.Enabled || messageAttribute.Module != module))
            {
                continue;
            }

            var action = registration.Action;
            var receiverMessage = TranslateType(message, registration.ReceiverType);
            if (message is IMessage messageData)
            {
                var messageContext = messageContextProvider.Get(messageData);
                messageContextRegistry.Set((IMessage)receiverMessage, messageContext);
            }
            
            tasks.Add(action(receiverMessage, serviceProvider, cancellationToken));
        }

        await Task.WhenAll(tasks);
    }

    private T TranslateType<T>(object value)
        => moduleSerializer.Deserialize<T>(moduleSerializer.Serialize(value));

    private object TranslateType(object value, Type type)
        => moduleSerializer.Deserialize(moduleSerializer.Serialize(value), type);
}