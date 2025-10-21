using Hangfire.Server;

namespace Nodi.Shared.Abstractions.BackgroundJobs;

public interface IBackgroundJobWorker
{
    Task DoJobAsync(PerformContext performContext);
}