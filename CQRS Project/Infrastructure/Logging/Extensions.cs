using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nodi.Shared.Abstractions.Commands;
using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Abstractions.Events;
using Nodi.Shared.Abstractions.Queries;
using Nodi.Shared.Infrastructure.Logging.Decorators;
using Nodi.Shared.Infrastructure.Logging.Options;

namespace Nodi.Shared.Infrastructure.Logging;

public static class Extensions
{
    public static IServiceCollection AddLoggingDecorators(this IServiceCollection services)
    {
        services.TryDecorate(typeof(ICommandHandler<>), typeof(LoggingCommandHandlerDecorator<>));
        services.TryDecorate(typeof(IEventHandler<>), typeof(LoggingEventHandlerDecorator<>));
        services.TryDecorate(typeof(IQueryHandler<,>), typeof(LoggingQueryHandlerDecorator<,>));

        return services;
    }

    public static IApplicationBuilder UseLogging(this IApplicationBuilder app, IConfiguration configuration)
    {
        var section = configuration.GetSection(LoggerOptions.Logger);
        var loggerOptions = section.GetOptions<LoggerOptions>();

        app.Use(async (ctx, next) =>
        {
            Stopwatch timer = new();
            var logger = ctx.RequestServices.GetRequiredService<ILogger<IUserContext>>();
            var context = ctx.RequestServices.GetRequiredService<IUserContext>();
            logger.LogInformation("Started processing a request [Request ID: '{RequestId}', Correlation ID: '{CorrelationId}', Trace ID: '{TraceId}', User ID: '{UserId}']...",
                context.RequestId, context.CorrelationId, context.TraceId, context.Identity.IsAuthenticated ? context.Identity.UserId : string.Empty);

            timer.Start();
            await next();
            timer.Stop();

            var elapsedMs = timer.ElapsedMilliseconds;

            if (elapsedMs <= loggerOptions.ElapsedMsWarningThreshold)
            {
                logger.LogInformation("Finished processing a request after {ElapsedMs} ms, with status code: {StatusCode} [Request ID: '{RequestId}', Correlation ID: '{CorrelationId}', Trace ID: '{TraceId}', User ID: '{UserId}']",
                    elapsedMs, ctx.Response.StatusCode, context.RequestId, context.CorrelationId, context.TraceId, context.Identity.IsAuthenticated ? context.Identity.UserId : string.Empty);
            }
            else
            {
                logger.LogWarning("Long Running request request finished after {ElapsedMs} ms, with status code: {StatusCode} [Request ID: '{RequestId}', Correlation ID: '{CorrelationId}', Trace ID: '{TraceId}', User ID: '{UserId}']",
                    elapsedMs, ctx.Response.StatusCode, context.RequestId, context.CorrelationId, context.TraceId, context.Identity.IsAuthenticated ? context.Identity.UserId : string.Empty);
            }
        });

        return app;
    }
}