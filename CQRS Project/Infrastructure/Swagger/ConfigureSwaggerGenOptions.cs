using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Nodi.Shared.Infrastructure.Swagger;

public class ConfigureSwaggerGenOptions(IApiVersionDescriptionProvider apiVersionDescriptionProvider, IOptions<AzureAdB2COptions> azureAdB2COptions)
    : IConfigureOptions<SwaggerGenOptions>
{
    private readonly AzureAdB2COptions _azureAdB2COptions = azureAdB2COptions.Value;

    public void Configure(SwaggerGenOptions options)
    {
        foreach (var description in apiVersionDescriptionProvider.ApiVersionDescriptions)
        {
            options.SwaggerDoc(description.GroupName, CreateOpenApiInfo(description));
        }
        
        options.CustomSchemaIds(x => x.FullName);
        options.OperationFilter<SwaggerDefaultValues>();
        
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            In = ParameterLocation.Header,
            Description = "Please enter token",
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            BearerFormat = "JWT",
            Scheme = "bearer"
        });
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type=ReferenceType.SecurityScheme,
                        Id="Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

        options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Description = "Microsoft Entra External ID Authentication",
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                { 
                    AuthorizationUrl = new Uri($"{_azureAdB2COptions.Instance}/{_azureAdB2COptions.Domain}/{_azureAdB2COptions.SignUpSignInPolicyId}/oauth2/v2.0/authorize"),
                    TokenUrl = new Uri($"{_azureAdB2COptions.Instance}/{_azureAdB2COptions.Domain}/{_azureAdB2COptions.SignUpSignInPolicyId}/oauth2/v2.0/token"),
                    Scopes = new Dictionary<string, string>
                    {
                        {"https://nodiplatform.onmicrosoft.com/nodi-platform-webapi/customers.write", "customers.write"},
                        {"https://nodiplatform.onmicrosoft.com/nodi-platform-webapi/customers.read", "customers.read"},
                        {"https://nodiplatform.onmicrosoft.com/nodi-platform-webapi/admin.delete", "admin.delete"},
                        {"https://nodiplatform.onmicrosoft.com/nodi-platform-webapi/admin.write", "admin.write"},
                        {"https://nodiplatform.onmicrosoft.com/nodi-platform-webapi/admin.read", "admin.read"}
                    }
                }
            }
        });
        
        options.AddSecurityRequirement(new OpenApiSecurityRequirement 
        {
            {
                new OpenApiSecurityScheme {
                    Reference = new OpenApiReference {
                        Type = ReferenceType.SecurityScheme,
                        Id = "oauth2"
                    }
                },
                [_azureAdB2COptions.Scopes]
            }
        });
    }
    
    private static OpenApiInfo CreateOpenApiInfo(ApiVersionDescription description)
    {
        var info = new OpenApiInfo
        {
            Title = "Nodi API",
            Version = description.ApiVersion.ToString()
        };

        if (description.IsDeprecated)
        {
            info.Description += " (deprecated)";
        }

        return info;
    }
}
