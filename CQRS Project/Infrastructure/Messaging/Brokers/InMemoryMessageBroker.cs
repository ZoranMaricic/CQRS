using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Abstractions.Messaging.Brokers;
using Nodi.Shared.Abstractions.Messaging.Contexts;
using Nodi.Shared.Abstractions.Messaging.Dispatchers;
using Nodi.Shared.Abstractions.Messaging.Outbox;
using Nodi.Shared.Abstractions.Modules;
using Nodi.Shared.Infrastructure.Messaging.Contexts;
using Nodi.Shared.Infrastructure.Messaging.Dispatchers;

namespace Nodi.Shared.Infrastructure.Messaging.Brokers;

public class InMemoryMessageBroker(
    IModuleClient moduleClient,
    IAsyncMessageDispatcher asyncMessageDispatcher,
    IUserContext userContext,
    IMessageContextRegistry messageContextRegistry,
    IOptions<MessagingOptions> messagingOptions,
    ILogger<InMemoryMessageBroker> logger,
    IServiceProvider serviceProvider,
    IOutboxBroker outboxBroker
    )
    : IMessageBroker
{
    private readonly bool _useAsyncDispatcher = messagingOptions.Value.UseAsyncDispatcher;

    public Task PublishAsync(IMessage message, CancellationToken cancellationToken = default)
        => PublishAsync(cancellationToken, message);

    public Task PublishAsync(IMessage[] messages, CancellationToken cancellationToken = default)
        => PublishAsync(cancellationToken, messages);

    private async Task PublishAsync(CancellationToken cancellationToken, params IMessage[]? messages)
    {
        if (messages is null)
        {
            return;
        }

        messages = messages.Where(x => x is not null).ToArray();

        if (!messages.Any())
        {
            return;
        }

        foreach (var message in messages)
        {
            var messageContext = new MessageContext(Guid.NewGuid(), userContext);
            messageContextRegistry.Set(message, messageContext);

            var module = message.GetModuleName();
            var name = message.GetType().Name.Underscore();
            var requestId = userContext.RequestId;
            var traceId = userContext.TraceId;
            var userId = userContext.Identity?.UserId;
            var messageId = messageContext.MessageId;
            var correlationId = messageContext.UserContext.CorrelationId;

            logger.LogInformation(
                "Publishing a message: {Name} ({Module}) [Request ID: {RequestId}, Message ID: {MessageId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}]...",
                name, module, requestId, messageId, correlationId, traceId, userId);
        }

        if (outboxBroker?.Enabled == true)
        {
            await outboxBroker.SendAsync(messages);
            return;
        }

        if (_useAsyncDispatcher)
        {
            await Task.WhenAll(messages.Select(message => asyncMessageDispatcher.PublishAsync(message, cancellationToken)));
        }
        else
        {
            foreach (var message in messages)
            {
                await moduleClient.PublishAsync(message, serviceProvider, cancellationToken);
            }
        }
    }
}