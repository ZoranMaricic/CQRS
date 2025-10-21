using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Messaging.Outbox;
using Nodi.Shared.Abstractions.Time;

namespace Nodi.Shared.Infrastructure.Messaging.Outbox;

public class OutboxCleanupProcessor(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<OutboxOptions> outboxOptions,
    IClock clock,
    ILogger<OutboxCleanupProcessor> logger)
    : BackgroundService
{
    private readonly TimeSpan _interval = outboxOptions.Value.OutboxCleanupInterval ?? TimeSpan.FromHours(1);
    private readonly bool _enabled = outboxOptions.Value.Enabled;
    private readonly TimeSpan _startDelay = outboxOptions.Value.StartDelay ?? TimeSpan.FromSeconds(5);
    private int _isProcessing;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            return;
        }

        await Task.Delay(_startDelay, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            if (Interlocked.Exchange(ref _isProcessing, 1) == 1)
            {
                await Task.Delay(_interval, stoppingToken);
                continue;
            }

            logger.LogTrace("Started cleaning up outbox messages...");
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            using (var scope = serviceScopeFactory.CreateScope())
            {
                try
                {
                    var outboxes = scope.ServiceProvider.GetServices<IOutbox>();
                    var tasks = outboxes.Select(outbox => outbox.CleanupAsync(clock.UtcNow().Subtract(_interval)));
                    await Task.WhenAll(tasks);
                }
                catch (Exception exception)
                {
                    logger.LogError("There was an error when processing outbox.");
                    logger.LogError(exception, exception.Message);
                }
                finally
                {
                    Interlocked.Exchange(ref _isProcessing, 0);
                    stopwatch.Stop();
                    logger.LogTrace($"Finished cleaning up outbox messages in {stopwatch.ElapsedMilliseconds} ms.");
                }
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}