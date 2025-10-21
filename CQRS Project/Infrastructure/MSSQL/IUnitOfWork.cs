namespace Nodi.Shared.Infrastructure.MSSQL;

public interface IUnitOfWork
{
    Task ExecuteAsync(Func<Task> action);
    Task CommitAsync();
}