using Humanizer;
using Microsoft.Extensions.Logging;
using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Infrastructure.Logging.Decorators;

[Decorator]
public sealed class LoggingQueryHandlerDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> handler,
    IUserContext userContext,
    ILogger<LoggingQueryHandlerDecorator<TQuery, TResult>> logger)
    : IQueryHandler<TQuery, TResult>
    where TQuery : class, IQuery<TResult>
{
    public async Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
    {
        var module = query.GetModuleName();
        var name = query.GetType().Name.Underscore();
        var requestId = userContext.RequestId;
        var correlationId = userContext.CorrelationId;
        var traceId = userContext.TraceId;
        var userId = userContext.Identity?.UserId;
        logger.LogInformation("Handling a query: {Name} ({Module}) [Request ID: {RequestId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}]...",
            name, module, requestId, correlationId, traceId, userId);
        var result = await handler.HandleAsync(query, cancellationToken);
        logger.LogInformation("Handled a query: {Name} ({Module}) [Request ID: {RequestId}, Correlation ID: {CorrelationId}, Trace ID: '{TraceId}', User ID: '{UserId}]",
            name, module, requestId, correlationId, traceId, userId);

        return result;
    }
}