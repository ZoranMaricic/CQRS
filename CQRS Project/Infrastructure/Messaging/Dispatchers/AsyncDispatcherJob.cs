using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nodi.Shared.Abstractions.Messaging.Dispatchers;
using Nodi.Shared.Abstractions.Modules;
using Nodi.Shared.Infrastructure.Contexts;

namespace Nodi.Shared.Infrastructure.Messaging.Dispatchers;

public sealed class AsyncDispatcherJob(
    IMessageChannel messageChannel,
    IModuleClient moduleClient,
    ContextAccessor contextAccessor,
    ILogger<AsyncDispatcherJob> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Running the async dispatcher.");
        await foreach (var envelope in messageChannel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                contextAccessor.UserContext ??= envelope.MessageContext.UserContext;
                await moduleClient.PublishAsync(envelope.Message, default, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, exception.Message);
            }
        }

        logger.LogInformation("Finished running the async dispatcher.");
    }
}