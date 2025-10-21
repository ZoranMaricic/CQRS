using System.Reflection;
using System.Text.Json.Serialization;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using JorgeSerrano.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodi.Shared.Abstractions.Dispatcher;
using Nodi.Shared.Abstractions.Modules;
using Nodi.Shared.Abstractions.Serializers;
using Nodi.Shared.Abstractions.Time;
using Nodi.Shared.Infrastructure.Api;
using Nodi.Shared.Infrastructure.Auth;
using Nodi.Shared.Infrastructure.Auth.Middlewares;
using Nodi.Shared.Infrastructure.Commands;
using Nodi.Shared.Infrastructure.Contexts;
using Nodi.Shared.Infrastructure.Dispatchers;
using Nodi.Shared.Infrastructure.Events;
using Nodi.Shared.Infrastructure.Kernel;
using Nodi.Shared.Infrastructure.Messaging;
using Nodi.Shared.Infrastructure.Messaging.Outbox;
using Nodi.Shared.Infrastructure.Modules;
using Nodi.Shared.Infrastructure.MSSQL;
using Nodi.Shared.Infrastructure.Queries;
using Nodi.Shared.Infrastructure.Serializers;
using Nodi.Shared.Infrastructure.Swagger;
using Nodi.Shared.Infrastructure.Time;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.AspNetCore.Mvc.Versioning.Conventions;
using Microsoft.Extensions.Hosting;
using Nodi.Shared.Infrastructure.DynaHealth;
using Nodi.Shared.Infrastructure.Exact;
using Nodi.Shared.Infrastructure.Hangfire;
using Nodi.Shared.Infrastructure.InterCares;
using Nodi.Shared.Infrastructure.Logging;
using Nodi.Shared.Infrastructure.Versioning;

namespace Nodi.Shared.Infrastructure;

public static class Extensions
{
    private const string AzureAdB2CSectionName = "AzureAdB2C";
    private const string MsGraphSectionName = "MSGraph";
    private const string KeyVaultSectionName = "KeyVault";
    private const string CorrelationIdKey = "correlation-id";
    
    public static IServiceCollection AddModularInfrastructure(this IServiceCollection services,
        IConfiguration configuration, IList<Assembly> assemblies, IList<IModule> modules)
    {
        var disabledModules = new List<string>();
        foreach (var (key, value) in configuration.AsEnumerable())
        {
            if (!key.Contains(":module:enabled"))
            {
                continue;
            }

            if (!bool.Parse(value))
            {
                disabledModules.Add(key.Split(":")[0]);
            }
        }

        configuration.GetMsGraphOptions();
        configuration.GetKeyVaultOptions();
        services.Configure<KeyVaultOptions>(configuration.GetSection("KeyVault"));
        services.Configure<MSGraphOptions>(configuration.GetSection("MSGraph"));
        
        services.AddCorsPolicy();
        services.AddSwagger(configuration);
        services.AddMemoryCache();
        services.AddHttpClient();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddSingleton<IJsonSerializer, SystemTextJsonSerializer>();
        services.AddScoped<ISharedUnitOfWork, SharedUnitOfWork>();
        services.AddDynaHealth(configuration);
        services.AddInterCares(configuration);
        services.AddExactOnline(configuration);
        services.AddModuleInfo(modules);
        services.AddModuleRequests(assemblies);
        services.AddAuth(configuration);
        services.AddHangfire(configuration);
        services.AddContext();
        services.AddCommands(assemblies);
        services.AddQueries(assemblies);
        services.AddEvents(assemblies);
        services.AddDomainEvents(assemblies);
        services.AddMessaging(configuration);
        services.AddOutbox(configuration);
        services.AddSingleton<IClock, UtcClock>();
        services.AddSingleton<IDispatcher, InMemoryDispatcher>();
        
        services.AddOpenTelemetry()
            .UseAzureMonitor();
        
        services.AddRouting(opt => opt.LowercaseUrls = true);
        services.AddControllers()
            .AddJsonOptions(opt =>
            {
                opt.JsonSerializerOptions.PropertyNamingPolicy = new JsonSnakeCaseNamingPolicy();
                opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                opt.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
            })
            .ConfigureApplicationPartManager(manager =>
            {
                var removedParts = new List<ApplicationPart>();
                foreach (var disabledModule in disabledModules)
                {
                    var parts = manager.ApplicationParts.Where(x => x.Name.Contains(disabledModule,
                        StringComparison.InvariantCultureIgnoreCase));
                    removedParts.AddRange(parts);
                }

                foreach (var part in removedParts)
                {
                    manager.ApplicationParts.Remove(part);
                }
            });

        services.AddLoggingDecorators();
        
        services.AddApiVersioning(setup =>
        {
            setup.DefaultApiVersion = new ApiVersion(1, 0);
            setup.ReportApiVersions = true;
            setup.ApiVersionReader = new HeaderApiVersionReader("x-api-version");
            setup.Conventions.Add(new VersionByNamespaceConvention());
            setup.ErrorResponses = new NodiVersioningErrorProvider();
        });

        services.AddVersionedApiExplorer(o =>
        {
            o.GroupNameFormat = "'v'VVV";
            o.SubstituteApiVersionInUrl = true;
        });

        return services;
    }

    public static IApplicationBuilder UseModularInfrastructure(this IApplicationBuilder app,
        IServiceCollection serviceCollection, ConfigurationManager configurationManager,
        IWebHostEnvironment env)
    {
        app.UseMiddleware<RoleValidationMiddleware>();
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.All
        });
        app.UseCors("DefaultCorsPolicy");
        app.UseHangfire(configurationManager);
        app.UseContext();
        app.UseCorrelationId();
        app.UseModuleRequests();

        if (!env.IsProduction())
        {
            app.UseSwagger();
            
            var swaggerGenOptions = app.ApplicationServices.GetRequiredService<IApiVersionDescriptionProvider>();
        
            app.UseSwaggerUI(c =>
            {
                var azureAdB2COptions = configurationManager.GetAzureAddOptions();
                c.OAuthClientId(azureAdB2COptions.ClientId);
                c.OAuthUsePkce();
                c.OAuthScopeSeparator(" ");
                foreach (var description in swaggerGenOptions.ApiVersionDescriptions
                             .OrderByDescending(x => x.ApiVersion.MajorVersion)
                             .ThenByDescending(x => x.ApiVersion.MinorVersion))
                {
                    c.SwaggerEndpoint($"/swagger/{description.GroupName}/swagger.json",
                        $"Nodi API - {description.GroupName.ToUpper()}");
                }
            });
            app.UseReDoc(reDoc =>
            {
                reDoc.RoutePrefix = "docs";
            
                var latestVersion = swaggerGenOptions.ApiVersionDescriptions
                    .OrderByDescending(x => x.ApiVersion.MajorVersion)
                    .ThenByDescending(x => x.ApiVersion.MinorVersion)
                    .First().GroupName;
            
                reDoc.SpecUrl($"/swagger/{latestVersion}/swagger.json");
                reDoc.DocumentTitle = "Modular API";
            });
        }

        app.UseLogging(configurationManager);
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        
        return app;
    }
    
    private static AzureAdB2COptions GetAzureAddOptions(this IConfiguration configuration)
        => configuration.GetOptions<AzureAdB2COptions>(AzureAdB2CSectionName);
    
    private static MSGraphOptions GetMsGraphOptions(this IConfiguration configuration)
        => configuration.GetOptions<MSGraphOptions>(MsGraphSectionName);
    
    private static KeyVaultOptions GetKeyVaultOptions(this IConfiguration configuration)
        => configuration.GetOptions<KeyVaultOptions>(KeyVaultSectionName);

    public static T GetOptions<T>(this IConfiguration configuration, string sectionName) where T : new()
        => configuration.GetSection(sectionName).GetOptions<T>();
    public static T GetOptions<T>(this IConfigurationSection section) where T : new()
    {
        var options = new T();
        section.Bind(options);
        return options;
    }
    public static string GetModuleName(this object value)
        => value?.GetType().GetModuleName() ?? string.Empty;

    public static string GetModuleName(this Type type, string namespacePart = "Modules", int splitIndex = 2)
    {
        if (type?.Namespace is null)
        {
            return string.Empty;
        }

        return type.Namespace.Contains(namespacePart)
            ? type.Namespace.Split(".")[splitIndex].ToLowerInvariant()
            : string.Empty;
    }

    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
        => app.Use((ctx, next) =>
        {
            var correlationId = ctx.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString();
            ctx.Items[CorrelationIdKey] = correlationId;
            return next();
        });
    
    public static Guid? TryGetCorrelationId(this HttpContext context)
    {
        if (context.Items.TryGetValue(CorrelationIdKey, out var id) && id is string idString)
        {
            if (Guid.TryParse(idString, out var correlationId))
            {
                return correlationId;
            }
        }
        return null;
    }
}