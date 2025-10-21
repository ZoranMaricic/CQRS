using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Nodi.Shared.Infrastructure.Api;

public static class Extensions
{
    private const string CorsPolicyName = "DefaultCorsPolicy";
    public static IServiceCollection AddCorsPolicy(this IServiceCollection services)
    {
        return services
            .AddCors(cors =>
            {
                cors.AddPolicy(CorsPolicyName, corsBuilder =>
                {
                    corsBuilder
                        .WithOrigins("https://adcc-79-101-175-18.ngrok-free.app")
                        .AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });
            });
    }
    public static string GetUserIpAddress(this HttpContext? context)
    {
        if (context is null)
        {
            return string.Empty;
        }
            
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();
        if (context.Request.Headers.TryGetValue("x-forwarded-for", out var forwardedFor))
        {
            var ipAddresses = forwardedFor.ToString().Split(",", StringSplitOptions.RemoveEmptyEntries);
            if (ipAddresses.Any())
            {
                ipAddress = ipAddresses[0];
            }
        }

        return ipAddress ?? string.Empty;
    }
}