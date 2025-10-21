using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.DynaHealth;

namespace Nodi.Shared.Infrastructure.DynaHealth;

public static class Extensions
{
    public static IServiceCollection AddDynaHealth(this IServiceCollection services, IConfiguration configuration)
    {
        var authSection = configuration.GetSection("DynaHealth");

        services.Configure<DynaHealthOptions>(authSection);
        services.AddSingleton<IDynaHealthService, DynaHealthService>();

        return services;
    }
}