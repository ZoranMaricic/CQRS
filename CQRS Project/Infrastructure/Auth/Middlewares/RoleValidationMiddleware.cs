using System.IdentityModel.Tokens.Jwt;
using Azure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Nodi.Shared.Infrastructure.Swagger;

namespace Nodi.Shared.Infrastructure.Auth.Middlewares;

public class RoleValidationMiddleware(
    RequestDelegate next,
    IOptions<AzureAdB2COptions> azureAdB2COptions,
    IOptions<MSGraphOptions> msGraphOptions)
{
    private readonly AzureAdB2COptions _azureAdB2COptions = azureAdB2COptions.Value;
    private readonly MSGraphOptions _msGraphOptions = msGraphOptions.Value;

    public async Task Invoke(HttpContext context)
    {
        var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
        
        if (!string.IsNullOrEmpty(token) && !token.StartsWith("Basic"))
        {
            var jwtHandler = new JwtSecurityTokenHandler();
            var jwtToken = jwtHandler.ReadJwtToken(token);
            
            var issuer = jwtToken.Issuer;
            if (!issuer.StartsWith(_azureAdB2COptions.Instance, StringComparison.OrdinalIgnoreCase))
            {
                // Not a B2C token, let ASP.NET Core handle via [Authorize] + policies
                await next(context);
                return;
            }
            
            var userRole = jwtToken.Claims.FirstOrDefault(c => c.Type == _msGraphOptions.TokenKey)?.Value;
            if (string.IsNullOrEmpty(userRole))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            
            var userId = jwtToken.Subject;
            var scopes = new[] { ".default" };

            var clientSecretCredential = new ClientSecretCredential(
                _azureAdB2COptions.TenantId,
                _azureAdB2COptions.ClientId,
                _azureAdB2COptions.ClientSecret);

            var graphClient = new GraphServiceClient(clientSecretCredential, scopes);

            var user = await graphClient.Users[userId]
                .Request()
                .Select(_msGraphOptions.Key)
                .GetAsync();

            if (!user.AdditionalData.TryGetValue(_msGraphOptions.Key, out var graphRole) || graphRole == null)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            var role = graphRole.ToString();

            if (role != userRole)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }
        await next(context);
    }
}