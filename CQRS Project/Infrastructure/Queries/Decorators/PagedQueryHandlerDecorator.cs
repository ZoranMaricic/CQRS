using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Infrastructure.Queries.Decorators;

[Decorator]
public sealed class PagedQueryHandlerDecorator<TQuery, TResult>(IQueryHandler<TQuery, TResult> handler)
    : IQueryHandler<TQuery, TResult>
    where TQuery : class, IQuery<TResult>
{

    public async Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
    {
        const int maxResults = 100;
        const int defaultResults = 10;
            
        if (query is IPagedQuery pagedQuery)
        {
            if (pagedQuery.Page <= 0)
            {
                pagedQuery.Page = 1;
            }

            if (pagedQuery.Size <= 0)
            {
                pagedQuery.Size = defaultResults;
            }

            if (pagedQuery.Size > maxResults)
            {
                pagedQuery.Size = maxResults;
            }
        }

        return await handler.HandleAsync(query, cancellationToken);
    }
}