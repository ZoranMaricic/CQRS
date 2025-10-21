using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Dashboard.BasicAuthorization;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Nodi.Shared.Infrastructure.Hangfire;

public static class Extensions
{
    public static void AddHangfire(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHangfire(opt => opt
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(configuration["CustomerContext:ConnectionString"],
                new SqlServerStorageOptions
                {
                    QueuePollInterval = TimeSpan.FromSeconds(15),
                    SchemaName = "hangfire",
                    PrepareSchemaIfNecessary = true
                })
        );

        services.AddHangfireServer();

        // initialize Hangfire Storage
        services.BuildServiceProvider().GetServices<IBackgroundJobClient>();
    }

    public static void UseHangfire(this IApplicationBuilder app, ConfigurationManager configurationManager)
    {
        var dashboardLogin = configurationManager.GetSection("hangfire:dashboardLogin").Value!;
        var dashboardPassword = configurationManager.GetSection("hangfire:dashboardPassword").Value!;

        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization =
            [
                GetDashboardAuthorizationFilter(dashboardLogin, dashboardPassword)
            ]
        });

    }

    private static IDashboardAuthorizationFilter GetDashboardAuthorizationFilter(string login, string password)
    {
        return new BasicAuthAuthorizationFilter(new BasicAuthAuthorizationFilterOptions 
            {
                // Require secure connection for dashboard
                RequireSsl = true,
                // Users
                Users = 
                [
                    new BasicAuthAuthorizationUser
                    {
                        Login = login,
                        // Password as plain text, SHA1 will be used
                        PasswordClear = password
                    }
                ]
            }
        );
    }
}