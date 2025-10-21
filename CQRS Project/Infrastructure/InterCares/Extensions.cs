using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.InterCares;

namespace Nodi.Shared.Infrastructure.InterCares;

public static class Extensions
{
    public static IServiceCollection AddInterCares(this IServiceCollection services, IConfiguration configuration)
    {
        var authSection = configuration.GetSection("InterCares");
        
        services.Configure<InterCaresOptions>(authSection);
        services.AddSingleton<IInterCaresService, InterCaresService>();

        return services;
    }
}