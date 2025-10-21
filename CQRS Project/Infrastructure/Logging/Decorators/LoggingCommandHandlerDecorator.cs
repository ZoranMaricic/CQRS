using Humanizer;
using Microsoft.Extensions.Logging;
using Nodi.Shared.Abstractions.Commands;
using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Abstractions.Messaging.Contexts;

namespace Nodi.Shared.Infrastructure.Logging.Decorators;

[Decorator]
public sealed class LoggingCommandHandlerDecorator<T>(
    ICommandHandler<T> handler,
    IMessageContextProvider messageContextProvider,
    IUserContext userContext,
    ILogger<LoggingCommandHandlerDecorator<T>> logger)
    : ICommandHandler<T>
    where T : class, ICommand
{

    public async Task HandleAsync(T command, CancellationToken cancellationToken = default)
    {
        var module = command.GetModuleName();
        var name = command.GetType().Name.Underscore();
        var messageContext = messageContextProvider.Get(command);
        var requestId = userContext.RequestId;
        var traceId = userContext.TraceId;
        var userId = userContext.Identity?.UserId;
        var messageId = messageContext?.MessageId;
        var correlationId = messageContext?.UserContext.CorrelationId ?? userContext.CorrelationId;
        logger.LogInformation("Handling a command: {Name} ({Module}) [Request ID: {RequestId}, Message ID: {MessageId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}]'...",
            name, module, requestId, messageId, correlationId, traceId, userId);
        await handler.HandleAsync(command, cancellationToken);
        logger.LogInformation("Handled a command: {Name} ({Module}) [Request ID: {RequestId}, Message ID: {MessageId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}']",
            name, module, requestId, messageId, correlationId, traceId, userId);
    }
}