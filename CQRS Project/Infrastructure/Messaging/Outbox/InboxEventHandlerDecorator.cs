using Humanizer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Events;
using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Messaging.Outbox;

namespace Nodi.Shared.Infrastructure.Messaging.Outbox;

[Decorator]
public class InboxEventHandlerDecorator<T>(
    IEventHandler<T> handler,
    IServiceProvider serviceProvider,
    IMessageContextProvider messageContextProvider,
    InboxTypeRegistry inboxTypeRegistry,
    IOptions<OutboxOptions> options)
    : IEventHandler<T>
    where T : class, IEvent
{
    private readonly bool _enabled = options.Value.Enabled;

    public async Task HandleAsync(T @event, CancellationToken cancellationToken = default)
    {
        if (_enabled)
        {
            var inboxType = inboxTypeRegistry.Resolve<T>();
            if (inboxType is null)
            {
                await handler.HandleAsync(@event, cancellationToken);
                return;
            }

            using var scope = serviceProvider.CreateScope();
            var inbox = (IInbox) serviceProvider.GetRequiredService(inboxType);
            var context = messageContextProvider.Get(@event);
            var name = @event.GetType().Name.Underscore();
            await inbox.HandleAsync(context.MessageId, name, () => handler.HandleAsync(@event, cancellationToken));
            return;
        }

        await handler.HandleAsync(@event, cancellationToken);
    }
}