using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Messaging.Outbox;

namespace Nodi.Shared.Infrastructure.Messaging.Outbox;

public class OutboxBroker(
    IServiceProvider serviceProvider,
    OutboxTypeRegistry registry,
    IOptions<OutboxOptions> options)
    : IOutboxBroker
{
    public bool Enabled { get; } = options.Value.Enabled;

    public async Task SendAsync(params IMessage[] messages)
    {
        var message = messages[0]; // Not possible to send messages from different modules at once
        var outboxType = registry.Resolve(message);
        if (outboxType is null)
        {
            throw new InvalidOperationException($"Outbox is not registered for module: '{message.GetModuleName()}'.");
        }

        using var scope = serviceProvider.CreateScope();
        var outbox = (IOutbox)scope.ServiceProvider.GetRequiredService(outboxType);
        await outbox.SaveAsync(messages);
    }
}