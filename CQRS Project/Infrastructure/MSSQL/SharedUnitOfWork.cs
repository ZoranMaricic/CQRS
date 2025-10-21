using System.Data.Common;
using System.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Nodi.Shared.Infrastructure.MSSQL;

public interface ISharedUnitOfWork
{
    Task ApplyMigrations();
    Task CommitAsync();
}

public class SharedUnitOfWork(IEnumerable<DbContext> contexts)
    : ISharedUnitOfWork
{
    private const int MaxRetryCount = 5;
    private const string ConcurrentExceptionCode = "1205";
    private readonly TimeSpan _retryDelay = TimeSpan.FromMilliseconds(500);
    public async Task ApplyMigrations()
    {
        var orderedContexts = OrderContextsBasedOnDependencies(contexts);
        foreach (var dbContext in orderedContexts)
        {
            await dbContext.Database.MigrateAsync();
            await dbContext.Database.OpenConnectionAsync();
        }
    }
    public async Task CommitAsync()
    {

        var ctxs = contexts.Where(c => c.ChangeTracker.HasChanges()).ToList();

        if (!ctxs.Any())
        {
            return;
        }

        await CommitTransactionsWithRetryAsync(ctxs, 0);
    }
    
    private async Task CommitTransactionsWithRetryAsync(List<DbContext> ctxs, int i, int retryCount = 0)
    {
        try
        {
            await ctxs[i].Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                if (i == ctxs.Count - 1)
                {
                    var transactionOptions = new TransactionOptions
                    {
                        IsolationLevel = IsolationLevel.ReadCommitted // explicitly setting ReadCommitted
                    };

                    using var transaction = new TransactionScope(TransactionScopeOption.Required, transactionOptions, TransactionScopeAsyncFlowOption.Enabled);

                    foreach (var dbContext in ctxs)
                    {
                        await dbContext.SaveChangesAsync();
                    }

                    transaction.Complete();
                }
                else
                {
                    await CommitTransactionsWithRetryAsync(ctxs, i + 1);
                }
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is DbException msEx && msEx.SqlState == ConcurrentExceptionCode)
        {
            retryCount++;
            if (retryCount > MaxRetryCount)
            {
                throw; // rethrow the exception if max retries exceeded
            }

            await Task.Delay(_retryDelay);
            await CommitTransactionsWithRetryAsync(ctxs, i, retryCount);
        }
    }
    
    // Contexts must be ordered correctly so migrations will work on clean slate database
    // in case of first time setting up the project and integration tests db setup
    private List<DbContext> OrderContextsBasedOnDependencies(IEnumerable<DbContext> dbContexts)
    {
        var contextOrder = new List<string>
        {
            "ProductsDbContext",
            "CustomersDbContext",
            "ServicesDbContext",
        };

        var orderedContexts = dbContexts.OrderBy(c => contextOrder.IndexOf(c.GetType().Name)).ToList();

        return orderedContexts;
    }
}