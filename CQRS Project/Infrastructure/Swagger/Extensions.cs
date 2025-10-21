using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Nodi.Shared.Infrastructure.Swagger;

public static class Extensions
{
    public static IServiceCollection AddSwagger(this IServiceCollection svc, IConfiguration cfg)
    {
        svc.AddSwaggerGen(o =>
        {
            o.OperationFilter<SwaggerDefaultValues>();
        });
        svc.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerGenOptions>();
        svc.Configure<AzureAdB2COptions>(cfg.GetSection("AzureAdB2C"));
        return svc;
    }
} 