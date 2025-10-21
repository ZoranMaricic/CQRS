using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Exact;
using Nodi.Shared.Infrastructure.Auth;

namespace Nodi.Shared.Infrastructure.Exact;

public class ExactOnlineAuthorizer(HttpClient httpClient, IOptions<KeyVaultOptions> vaultOptions,
    ILogger<ExactOnlineAuthorizer> logger) : IExactOnlineAuthorizer
{
    private readonly KeyVaultOptions _vaultOptions = vaultOptions.Value;
    private readonly SecretClient _secretClient =
        new(new Uri(vaultOptions.Value.VaultUri), new DefaultAzureCredential());
    private const string TokenEndpoint = "https://start.exactonline.nl/api/oauth2/token";
    
    public async Task<(string, string)> SendAsync(bool isSendingFirstTime)
    {
        var exactOnlineAccessToken 
            = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineAccessToken);

        var accessTokenExpiresAt = exactOnlineAccessToken.Value.Properties.ExpiresOn ?? 
                                   exactOnlineAccessToken.Value.Properties.CreatedOn;
        
        if (DateTimeOffset.Compare(DateTimeOffset.UtcNow, exactOnlineAccessToken.Value.Properties.ExpiresOn.Value) >= 0 
            || !isSendingFirstTime)
        {
            logger.LogWarning("Access token has expired. Refreshing token...");
            var exactTokenResponse = await RefreshAccessTokenAsync();

            return (exactTokenResponse.AccessToken, exactTokenResponse.RefreshToken);
        }

        logger.LogInformation("Access token is still valid. Proceeding with request.");
        var accessToken = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineAccessToken);
        var refreshToken = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineRefreshToken);
        
        return (accessToken.Value.Value, refreshToken.Value.Value);
    }
    
    private async Task<ExactTokenResponse> RefreshAccessTokenAsync(string? newAccessToken = null, string? newRefreshToken = null)
    {
        try
        {
            if (newAccessToken != null && newRefreshToken != null)
            {
                await StoreTokensToKeyVault(newAccessToken, newRefreshToken);

                return new ExactTokenResponse
                {
                    AccessToken = newAccessToken,
                    RefreshToken = newRefreshToken
                };
            }
            
            logger.LogInformation("Fetching client credentials from Key Vault.");
            
            var exactClientId = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineClientId);
            var exactClientSecret = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineClientSecret);
            var exactRefreshToken = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineRefreshToken);
        
            var requestData = new Dictionary<string, string>
            {
                { "grant_type", "refresh_token" },
                { "client_id", exactClientId.Value.Value },
                { "client_secret", exactClientSecret.Value.Value },
                { "refresh_token", exactRefreshToken.Value.Value }
            };
            
            logger.LogInformation("Requesting new access token from Exact Online...");
            
            var requestContent = new FormUrlEncodedContent(requestData);
            var response = await httpClient.PostAsync(TokenEndpoint, requestContent);
            
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Failed to refresh the access token. Status Code: {StatusCode}, Response: {Response}",
                    response.StatusCode, await response.Content.ReadAsStringAsync());
                throw new Exception("Failed to refresh the access token.");
            }
            
            var responseJson = await response.Content.ReadAsStringAsync();
            var tokenResponse = JsonSerializer.Deserialize<ExactTokenResponse>(responseJson);
            
            if (tokenResponse == null)
            {
                logger.LogError("Token response was null. Unable to update credentials.");
                throw new Exception("Invalid token response.");
            }

            await StoreTokensToKeyVault(tokenResponse.AccessToken, tokenResponse.RefreshToken);
            
            return tokenResponse;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while refreshing the access token.");
            throw;
        }
    }

    public async Task StoreTokensToKeyVault(string accessToken, string refreshToken)
    {
        logger.LogInformation("Preparing tokens to store in key vault.");

        var newAccessTokenSecret = new KeyVaultSecret(_vaultOptions.ExactOnlineAccessToken, accessToken);
        newAccessTokenSecret.Properties.ExpiresOn = DateTime.UtcNow.AddMinutes(9);
        await _secretClient.SetSecretAsync(newAccessTokenSecret);
                
        var newRefreshTokenSecret = new KeyVaultSecret(_vaultOptions.ExactOnlineRefreshToken, refreshToken);
        newRefreshTokenSecret.Properties.ExpiresOn = DateTime.UtcNow.AddDays(29);
        await _secretClient.SetSecretAsync(newRefreshTokenSecret);

        logger.LogInformation("Successfully stored tokens in key vault.");
    }

    public async Task ConvertAuthCodeToTokens(string authorizationCode, string redirectUri)
    {
        var decodedAuthCode = authorizationCode.Replace("%21", "!");

        logger.LogInformation("Fetching client credentials from Key Vault.");

        var exactClientId = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineClientId);
        var exactClientSecret = await _secretClient.GetSecretAsync(_vaultOptions.ExactOnlineClientSecret);

        var requestData = new Dictionary<string, string>
            {
                { "grant_type", "authorization_code" },
                { "client_id", exactClientId.Value.Value },
                { "client_secret", exactClientSecret.Value.Value },
                { "redirect_uri", redirectUri },
                { "code", decodedAuthCode },
            };

        logger.LogInformation("Requesting new token pair from Exact Online based on authorization code");

        var requestContent = new FormUrlEncodedContent(requestData);
        var response = await httpClient.PostAsync(TokenEndpoint, requestContent);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Failed to refresh the access token. Status Code: {StatusCode}, Response: {Response}",
                response.StatusCode, await response.Content.ReadAsStringAsync());
            throw new Exception("Failed to refresh the access token.");
        }

        var responseJson = await response.Content.ReadAsStringAsync();
        var tokenResponse = JsonSerializer.Deserialize<ExactTokenResponse>(responseJson);

        if (tokenResponse == null)
        {
            logger.LogError("Token response was null. Unable to update credentials.");
            throw new Exception("Invalid token response.");
        }

        await StoreTokensToKeyVault(tokenResponse.AccessToken, tokenResponse.RefreshToken);
    }
}

public class ExactTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = null!;
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; }  = null!;
}