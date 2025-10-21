using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.InterCares;
using Nodi.Shared.Abstractions.InterCares.Dto;
using Nodi.Shared.Infrastructure.Auth;

namespace Nodi.Shared.Infrastructure.InterCares;

public class InterCaresService(IOptions<InterCaresOptions> options, HttpClient httpClient,
    IOptions<KeyVaultOptions> vaultOptions, ILogger<InterCaresService> logger) : IInterCaresService
{
    private readonly InterCaresOptions _options = options.Value;
    private readonly KeyVaultOptions _vaultOptions = vaultOptions.Value;

    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin),
        WriteIndented = true
    };


public async Task<InterCaresResponseDto?> PlaceOrder(InterCaresServiceOrderDto interCaresServiceOrderDto)
    {
        var authToken = await AuthorizeInterCaresApiRequests();
        
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

        var json = JsonSerializer.Serialize(interCaresServiceOrderDto, _serializerOptions);
        
        logger.LogInformation($"Prepared json to send REST request: {json}");

        var content = new StringContent(json, Encoding.UTF8, "application/json"); 
        
        logger.LogInformation("Sending http REST ServiceOrder request to InterCares.");
        var response = await httpClient.PostAsync(_options.ApiUrl, content);
        logger.LogInformation($"Response content from InterCares: {response.Content.ReadAsStringAsync()}");
        
        var responseString = await response.Content.ReadAsStringAsync();

        logger.LogInformation("Finished processing InterCares service order request.");
        var result = JsonSerializer.Deserialize<InterCaresResponseDto>(responseString, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        logger.LogInformation($"Inter cares service order response deserialized:{result}");
        
        return result;
    }

    public async Task<InterCaresResponseDto?> CreateLocation(InterCaresLocationDto interCaresLocationDto)
    {
        var authToken = await AuthorizeInterCaresApiRequests();
        
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
        
        var json = JsonSerializer.Serialize(interCaresLocationDto, _serializerOptions);
        
        logger.LogInformation($"Prepared json to send REST request: {json}");

        var content = new StringContent(json, Encoding.UTF8, "application/json"); 
        
        logger.LogInformation("Sending http REST ServiceOrder request to InterCares location url.");
        var response = await httpClient.PostAsync(_options.LocationApiUrl, content);
        logger.LogInformation($"Response content from InterCares: {response.Content.ReadAsStringAsync()}");
        
        var responseString = await response.Content.ReadAsStringAsync();

        logger.LogInformation("Finished processing InterCares service order request.");
        var result = JsonSerializer.Deserialize<InterCaresResponseDto>(responseString, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        
        logger.LogInformation($"Inter cares service order response deserialized:{result}");
        
        return result;
    }

    public async Task<InterCaresResponseDto?> CreateInstalledProduct(InterCaresInstalledProductDto interCaresInstalledProductDto)
    {
        var authToken = await AuthorizeInterCaresApiRequests();
        
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
        
        var json = JsonSerializer.Serialize(interCaresInstalledProductDto, _serializerOptions);
        
        logger.LogInformation($"Prepared json to send REST request: {json}");

        var content = new StringContent(json, Encoding.UTF8, "application/json"); 
        
        logger.LogInformation("Sending http REST ServiceOrder request to InterCares location url.");
        var response = await httpClient.PostAsync(_options.ProductApiUrl, content);
        logger.LogInformation($"Response content from InterCares: {response.Content.ReadAsStringAsync()}");
        
        var responseString = await response.Content.ReadAsStringAsync();

        logger.LogInformation("Finished processing InterCares service order request.");
        var result = JsonSerializer.Deserialize<InterCaresResponseDto>(responseString, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        
        logger.LogInformation($"Inter cares service order response deserialized:{result}");
        
        return result;
    }

    private async Task<(string, string)> GetBackInterCaresCredentials()
    {
        logger.LogInformation("Accessing key vault secrets.");
        var client = new SecretClient(new Uri(_vaultOptions.VaultUri), new DefaultAzureCredential());
        
        var interCaresClientId = await client.GetSecretAsync(_vaultOptions.InterCaresClientId);
        var interCaresClientSecret = await client.GetSecretAsync(_vaultOptions.InterCaresClientSecret);
        
        return (interCaresClientId.Value.Value, interCaresClientSecret.Value.Value);
    }

    private async Task<string?> AuthorizeInterCaresApiRequests()
    {
        logger.LogInformation("Start processing InterCares service order request.");

        var interCaresCredentials = GetBackInterCaresCredentials();

        logger.LogInformation("Prepare http request message.");
        var authParams = new Dictionary<string, string>
        {
            { "client_id", interCaresCredentials.Result.Item1 },
            { "client_secret", interCaresCredentials.Result.Item2 },
            { "grant_type", "client_credentials" }
        };
        
        var authContent = new FormUrlEncodedContent(authParams);
        
        logger.LogInformation("Sending http REST token request to InterCares.");
        var authResponse = await httpClient.PostAsync(_options.TokenUrl, authContent);
        logger.LogInformation($"Is http token request success: {authResponse.IsSuccessStatusCode}");
        
        if (!authResponse.IsSuccessStatusCode)
        {
            logger.LogError($"Authentication failed: {await authResponse.Content.ReadAsStringAsync()}");
            throw new Exception($"Authentication failed: {await authResponse.Content.ReadAsStringAsync()}");
        }
        
        logger.LogInformation("Using token from response to prepare a http ServiceOrder request to InterCares.");
        var authResponseJson = await authResponse.Content.ReadAsStringAsync();
        var authToken = JsonSerializer.Deserialize<JsonElement>(authResponseJson).GetProperty("access_token").GetString();

        return authToken;
    }
}