using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Exact;

namespace Nodi.Shared.Infrastructure.Exact;

public static class Extensions
{
    public static IServiceCollection AddExactOnline(this IServiceCollection services, IConfiguration configuration)
    {
        var authSection = configuration.GetSection("Exact");
        
        services.Configure<ExactOptions>(authSection);
        services.AddScoped<IExactService, ExactService>();
        services.AddScoped<IExactOnlineAuthorizer, ExactOnlineAuthorizer>();

        return services;
    }
}