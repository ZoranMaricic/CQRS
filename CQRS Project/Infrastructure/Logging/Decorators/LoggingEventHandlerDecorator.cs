using Humanizer;
using Microsoft.Extensions.Logging;
using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Abstractions.Events;
using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Infrastructure.Logging.Decorators;

[Decorator]
public sealed class LoggingEventHandlerDecorator<T>(
    IEventHandler<T> handler,
    IMessageContextProvider messageContextProvider,
    IUserContext userContext,
    ILogger<LoggingEventHandlerDecorator<T>> logger)
    : IEventHandler<T>
    where T : class, IEvent
{
    public async Task HandleAsync(T @event, CancellationToken cancellationToken = default)
    {
        var module = @event.GetModuleName();
        var name = @event.GetType().Name.Underscore();
        var messageContext = messageContextProvider.Get(@event);
        var requestId = userContext.RequestId;
        var traceId = userContext.TraceId;
        var userId = userContext.Identity?.UserId;
        var messageId = messageContext?.MessageId;
        var correlationId = messageContext?.UserContext.CorrelationId ?? userContext.CorrelationId;
        logger.LogInformation("Handling an event: {Name} ({Module}) [Request ID: {RequestId}, Message ID: {MessageId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}]...",
            name, module, requestId, messageId, correlationId, traceId, userId);
        await handler.HandleAsync(@event, cancellationToken);
        logger.LogInformation("Handled an event: {Name} ({Module}) [Request ID: {RequestId}, Message ID: {MessageId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}]",
            name, module, requestId, messageId, correlationId, traceId, userId);
    }
}