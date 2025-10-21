using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Commands;
using Nodi.Shared.Abstractions.Events;
using Nodi.Shared.Abstractions.Queries;
using Nodi.Shared.Infrastructure.MSSQL.Decorators;

namespace Nodi.Shared.Infrastructure.MSSQL;

public static class Extensions
{
    public static Task<Paged<T>> PaginateAsync<T>(this IQueryable<T> data, IPagedQuery query,
        CancellationToken cancellationToken = default)
        => data.PaginateAsync(query.Page, query.Size, cancellationToken);

    public static async Task<Paged<T>> PaginateAsync<T>(this IQueryable<T> data, int page, int results,
        CancellationToken cancellationToken = default)
    {
        if (page <= 0)
        {
            page = 1;
        }

        results = results switch
        {
            <= 0 => 10,
            > 100 => 100,
            _ => results
        };

        var totalResults = await data.CountAsync();
        var totalPages = totalResults <= results ? 1 : (int)Math.Ceiling((double)totalResults / results);
        var result = await data.Skip((page - 1) * results).Take(results).ToListAsync(cancellationToken);

        return new Paged<T>(result, page, results, totalPages, totalResults);
    }

    public static Task<List<T>> SkipAndTakeAsync<T>(this IQueryable<T> data, IPagedQuery query,
        CancellationToken cancellationToken = default)
        => data.SkipAndTakeAsync(query.Page, query.Size, cancellationToken);

    public static async Task<List<T>> SkipAndTakeAsync<T>(this IQueryable<T> data, int page, int results,
        CancellationToken cancellationToken = default)
    {
        if (page <= 0)
        {
            page = 1;
        }

        results = results switch
        {
            <= 0 => 10,
            > 100 => 100,
            _ => results
        };

        return await data.Skip((page - 1) * results).Take(results).ToListAsync(cancellationToken);
    }

    public static IServiceCollection AddTransactionalDecorators(this IServiceCollection services)
    {
        services.TryDecorate(typeof(ICommandHandler<>), typeof(TransactionalCommandHandlerDecorator<>));
        services.TryDecorate(typeof(IEventHandler<>), typeof(TransactionalEventHandlerDecorator<>));

        return services;
    }
    public static IServiceCollection AddCustomerMsSql<T>(this IServiceCollection services, IConfiguration configuration)
        where T : DbContext
    {
        var options = configuration.GetOptions<CustomerMsSQLOptions>("CustomerContext");
        services.AddDbContext<T>(dbOptionsBuilder =>
        {
            dbOptionsBuilder.UseSqlServer(options.ConnectionString, opt =>
            {
                opt.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });
        
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<T>());
        
        services.AddSingleton(new UnitOfWorkTypeRegistry());
        
        return services;
    }

    public static IServiceCollection AddAdminMsSql<T>(this IServiceCollection services, IConfiguration configuration)
        where T : DbContext
    {
        var options = configuration.GetOptions<PlatformMsSQLOptions>("AdminContext");
        services.AddDbContext<T>(dbOptionsBuilder =>
        {
            dbOptionsBuilder.UseSqlServer(options.ConnectionString, opt =>
            {
                opt.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });
        
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<T>());
        services.AddSingleton(new UnitOfWorkTypeRegistry());
        
        return services;
    }

    public static IServiceCollection AddUnitOfWork<T>(this IServiceCollection services) where T : class, IUnitOfWork
    {
        services.AddScoped<IUnitOfWork, T>();
        services.AddScoped<T>();
        using var serviceProvider = services.BuildServiceProvider();
        serviceProvider.GetRequiredService<UnitOfWorkTypeRegistry>().Register<T>();

        return services;
    }
}