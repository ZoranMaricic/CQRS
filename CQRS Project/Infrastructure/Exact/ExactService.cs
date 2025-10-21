using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.Exact;
using Nodi.Shared.Abstractions.Exact.Dto;

namespace Nodi.Shared.Infrastructure.Exact;

public class ExactService(IExactOnlineAuthorizer exactOnlineAuthorizer,
    ILogger<ExactService> logger, IOptions<ExactOptions> options) : IExactService
{
    private readonly ExactOptions _options = options.Value;

    public async Task CreateSubscription(CreateSubscriptionRequest subscriptionRequest)
    {
        var accessAndRefreshExactTokens = await RefreshAndStoreExactTokens(true);
        var subscriptionUrl = _options.ExactUrl + _options.ExactDivision + _options.SubscriptionPath;
            
        logger.LogInformation("Constructed Subscription URL: {SubscriptionUrl}", subscriptionUrl);
            
        logger.LogInformation("Serializing subscription request content.");
            
        var json = JsonSerializer.Serialize(subscriptionRequest);
        logger.LogInformation("Serialized content: {Json}", json);
            
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        try
        {
            logger.LogInformation("Making post request");
            var response = await MakePostRequest(subscriptionUrl, content,accessAndRefreshExactTokens.Item1);
            
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Failed to create subscription. Status Code: {StatusCode}, Response: {Response}",
                    response.StatusCode, await response.Content.ReadAsStringAsync());
                throw new Exception("Failed to create the subscription.");
            }
            
            logger.LogInformation("Subscription created successfully.");
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning("Caught 401 Unauthorized. Refreshing token and retrying...");

            var refreshedTokens = await RefreshAndStoreExactTokens(false);
            var retryResponse = await MakePostRequest(subscriptionUrl, content, refreshedTokens.Item1);

            if (!retryResponse.IsSuccessStatusCode)
            {
                var errorContent = await retryResponse.Content.ReadAsStringAsync();
                logger.LogError("Retry after token refresh failed. Status Code: {StatusCode}, Response: {Response}",
                    retryResponse.StatusCode, errorContent);
                throw new Exception("Retry after token refresh failed.");
            }

            logger.LogInformation("Subscription created successfully after token refresh.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while creating the subscription.");
            throw;
        }
    }
    public async Task CreateInvoice(CreateInvoiceRequest invoiceRequest)
    {
        var accessAndRefreshExactTokens = await RefreshAndStoreExactTokens(true);
        var invoiceUrl = _options.ExactUrl + _options.ExactDivision + _options.InvoicePath;

        logger.LogInformation("Constructed Invoice URL: {InvoiceUrl}", invoiceUrl);
        logger.LogInformation("Serializing invoice request content.");

        var json = JsonSerializer.Serialize(invoiceRequest);
        logger.LogInformation("Serialized content: {Json}", json);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            logger.LogInformation("Making invoice POST request...");
            var response = await MakePostRequest(invoiceUrl, content, accessAndRefreshExactTokens.Item1);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Failed to create invoice. Status Code: {StatusCode}, Response: {Response}",
                    response.StatusCode, await response.Content.ReadAsStringAsync());
                throw new Exception("Failed to create the invoice.");
            }

            logger.LogInformation("Invoice created successfully.");
        }
        catch (UnauthorizedAccessException)
        {
            logger.LogWarning("Caught 401 Unauthorized. Refreshing token and retrying...");

            var refreshedTokens = await RefreshAndStoreExactTokens(false);
            var retryResponse = await MakePostRequest(invoiceUrl, content, refreshedTokens.Item1);

            if (!retryResponse.IsSuccessStatusCode)
            {
                var errorContent = await retryResponse.Content.ReadAsStringAsync();
                logger.LogError("Retry after token refresh failed. Status Code: {StatusCode}, Response: {Response}",
                    retryResponse.StatusCode, errorContent);
                throw new Exception("Retry after token refresh failed.");
            }

            logger.LogInformation("Invoice created successfully after token refresh.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while creating the invoice.");
            throw;
        }
    }

    public async Task<string?> CreateAccount(CreateAccountRequest createAccountRequest)
    {
        var accessAndRefreshExactTokens = await RefreshAndStoreExactTokens(true);
        var accountUrl = _options.ExactUrl + _options.ExactDivision + "/crm" + _options.AccountPath;
        
        logger.LogInformation("Constructed Account URL: {AccountUrl}", accountUrl);
        logger.LogInformation("Serializing account request content.");

        var json = JsonSerializer.Serialize(createAccountRequest);
        logger.LogInformation("Serialized content: {Json}", json);

        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        logger.LogInformation("Making account POST request...");
        var response = await MakePostRequest(accountUrl, content, accessAndRefreshExactTokens.Item1);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Failed to create account. Status Code: {StatusCode}, Response: {Response}",
                response.StatusCode, await response.Content.ReadAsStringAsync());
            throw new Exception("Failed to create the account.");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        
        var xml = XDocument.Parse(responseContent);
        
        XNamespace d = "http://schemas.microsoft.com/ado/2007/08/dataservices";
        XNamespace m = "http://schemas.microsoft.com/ado/2007/08/dataservices/metadata";
        
        var properties = xml.Descendants(m + "properties").FirstOrDefault();
        
        if (properties == null)
        {
            throw new Exception("Properties not found in the XML.");
        }
        
        return properties.Element(d + "ID")?.Value;
    }

    public async Task<Guid> CreateBankAccount(Guid exactId, string? bankAccountNumber, string personFullName)
    {
        var accessAndRefreshExactTokens = await RefreshAndStoreExactTokens(true);
        var bankAccountUrl = _options.ExactUrl + _options.ExactDivision + "/crm" + _options.BankAccountPath;
        
        logger.LogInformation("Constructed bank account URL: {bankAccountUrl}", bankAccountUrl);
        logger.LogInformation("Serializing bank account request content.");
        
        var json = JsonSerializer.Serialize(new {Account = exactId, BankAccount = bankAccountNumber, BankAccountHolderName = personFullName});
        logger.LogInformation("Serialized content: {Json}", json);

        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        logger.LogInformation("Making bank account POST request...");
        var response = await MakePostRequest(bankAccountUrl, content, accessAndRefreshExactTokens.Item1);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Failed to create bank account. Status Code: {StatusCode}, Response: {Response}",
                response.StatusCode, await response.Content.ReadAsStringAsync());
            throw new Exception("Failed to create the bank account.");
        }
        
        var responseContent = await response.Content.ReadAsStringAsync();

        var xml = XDocument.Parse(responseContent);

        XNamespace d = "http://schemas.microsoft.com/ado/2007/08/dataservices";
        XNamespace m = "http://schemas.microsoft.com/ado/2007/08/dataservices/metadata";

        var properties = xml.Descendants(m + "properties").FirstOrDefault();

        if (properties == null)
        {
            logger.LogError("Properties not found in the XML response.");
            throw new Exception("Properties not found in the XML response.");
        }

        var bankAccountId = properties.Element(d + "ID")?.Value;

        if (string.IsNullOrEmpty(bankAccountId))
        {
            logger.LogError("ID not found in the XML response.");
            throw new Exception("ID not found in the XML response.");
        }

        return Guid.Parse(bankAccountId);
    }

    public async Task CreateDirectDebitMandate(Guid exactId, Guid bankAccountNumberId, DateOnly orderDate, string personFullName)
    {
        var accessAndRefreshExactTokens = await RefreshAndStoreExactTokens(true);
        var directDebitUrl = _options.ExactUrl + _options.ExactDivision + "/cashflow" + _options.DirectDebitMandatesPath;
        
        logger.LogInformation("Constructed direct debit URL: {directDebitUrl}", directDebitUrl);
        logger.LogInformation("Serializing direct debit request content.");
        
        var json = JsonSerializer.Serialize(new
        {
            Account = exactId, 
            Description = personFullName,
            BankAccount = bankAccountNumberId, 
            PaymentType = 1,
            FirstSend = 1,
            SignatureDate = orderDate
        });
        logger.LogInformation("Serialized direct debit request content: {Json}", json);

        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        logger.LogInformation("Making direct debit mandate POST request...");
        var response = await MakePostRequest(directDebitUrl, content, accessAndRefreshExactTokens.Item1);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Failed to create direct debit mandate. Status Code: {StatusCode}, Response: {Response}",
                response.StatusCode, await response.Content.ReadAsStringAsync());
            throw new Exception("Failed to create direct debit mandate.");
        }
    }

    private async Task<(string, string)> RefreshAndStoreExactTokens(bool isSendingFirstTime)
    {
        try
        {
            logger.LogInformation("Fetching Exact Online tokens...");
            var newTokenPair = await exactOnlineAuthorizer.SendAsync(isSendingFirstTime);
            logger.LogInformation("Successfully retrieved Exact Online tokens.");

            return newTokenPair;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Failed to retrieve Exact Online tokens.");
            throw;
        }
    }
    
    private async Task<HttpResponseMessage> MakePostRequest(string url, StringContent content, string accessToken)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
        
        return await client.PostAsync(url, content);
    }
}