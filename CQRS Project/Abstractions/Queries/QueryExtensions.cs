using System.Linq.Expressions;

namespace Nodi.Shared.Abstractions.Queries;

public static class QueryExtensions
{
    public static IQueryable<T> ApplyFiltering<T>(this IQueryable<T> query, Dictionary<string, string>? filters,
        Dictionary<string, Expression<Func<T, object>>> mapping)
    {
        if (filters == null || filters.Count == 0) return query;

        foreach (var filter in filters)
        {
            if (!mapping.TryGetValue(filter.Key, out var expression)) continue;
            
            var parameter = expression.Parameters[0];
            var body = expression.Body is UnaryExpression unary ? unary.Operand : expression.Body;

            var filterValue = Expression.Constant(filter.Value);
            var toStringMethod = typeof(object).GetMethod("ToString");
            var propertyAsString = Expression.Call(body, toStringMethod!);

            var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) })!;
            var containsExpr = Expression.Call(propertyAsString, containsMethod, filterValue);

            var lambda = Expression.Lambda<Func<T, bool>>(containsExpr, parameter);
            query = query.Where(lambda);
        }

        return query;
    }

    public static IQueryable<T> ApplySorting<T>(this IQueryable<T> query, string? orderBy, string? sortOrder,
        Dictionary<string, Expression<Func<T, object>>> mapping)
    {
        if (string.IsNullOrWhiteSpace(orderBy)) return query;
        if (!mapping.TryGetValue(orderBy, out var expression)) return query;

        return sortOrder?.ToLower() == "desc"
            ? query.OrderByDescending(expression)
            : query.OrderBy(expression);
    }
}