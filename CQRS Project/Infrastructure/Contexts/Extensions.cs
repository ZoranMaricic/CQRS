using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Nodi.Shared.Infrastructure.Contexts;

public static class Extensions
{
    public static IServiceCollection AddContext(this IServiceCollection services)
    {
        services.AddSingleton<ContextAccessor>();
        services.AddTransient(sp => sp.GetRequiredService<ContextAccessor>().UserContext);
        services.AddTransient(sp => sp.GetRequiredService<ContextAccessor>().UserContext.Identity);
            
        return services;
    }

    public static IApplicationBuilder UseContext(this IApplicationBuilder app)
    {
        app.Use((ctx, next) =>
        {
            var context = new UserContext(ctx);
            ctx.RequestServices.GetRequiredService<ContextAccessor>().UserContext = context;
                
            return next();
        });
            
        return app;
    }
}