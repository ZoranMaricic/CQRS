using System.IO.Compression;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nodi.Shared.Abstractions.DynaHealth;
using Nodi.Shared.Abstractions.DynaHealth.Dto;
using Nodi.Shared.Infrastructure.Auth;

namespace Nodi.Shared.Infrastructure.DynaHealth;

public class DynaHealthService(IOptions<DynaHealthOptions> options, 
    HttpClient httpClient, 
    IOptions<KeyVaultOptions> vaultOptions,
    ILogger<DynaHealthService> logger) : IDynaHealthService
{
    private readonly DynaHealthOptions _options = options.Value;
    private readonly KeyVaultOptions _vaultOptions = vaultOptions.Value;
    private const string NamespaceTempuri = "http://tempuri.org/";
    private const string NamespaceSoap = "http://schemas.xmlsoap.org/soap/envelope/";

    public async Task<DynaHealthResponseDto> PlaceOrder(DynaHealthServiceOrderDto dynaHealthServiceOrderDto)
    {
        logger.LogInformation("Start processing DynaHealth service order request.");
        
        var initialResponse = await GenerateServiceOrderEntryXmlAndSendRequest(dynaHealthServiceOrderDto);
        if (initialResponse == null)
        {
            logger.LogInformation("DynaHealth service order request failed.");
            return CreateErrorResponse();
        }
        
        var orderId = ParseInitialOrderResponse(initialResponse);
        if (string.IsNullOrEmpty(orderId))
        {
            logger.LogInformation("Failed to parse OrderID from initial response.");
            return CreateErrorResponse();
        }
        
        var retrieveResponse = await RetrieveOrderDetails(orderId);
        if (retrieveResponse == null)
        {
            logger.LogInformation("Failed to retrieve order details.");
            return CreateErrorResponse();
        }
        
        var responseDto = ParseRetrieveOrderResponse(retrieveResponse);
        responseDto.OrderId = orderId;
        
        logger.LogInformation("Finished processing DynaHealth service order request.");
        return responseDto;
    }

    private DynaHealthResponseDto CreateErrorResponse() => new()
    {
        TrackAndTraceUrl = null,
        OrderId = null,
        ResponseCode = 2
    };

    private async Task<XDocument?> GenerateServiceOrderEntryXmlAndSendRequest(DynaHealthServiceOrderDto dynaHealthServiceOrderDto)
    {
        try
        {
            logger.LogInformation("Accessing key vault secrets.");
            var client = new SecretClient(new Uri(_vaultOptions.VaultUri), new DefaultAzureCredential());
            var password = await client.GetSecretAsync(_vaultOptions.DynaHealthPassword);
            var loginName = await client.GetSecretAsync(_vaultOptions.DynaHealthLoginName);
            
            logger.LogInformation("Load xml envelope.");
            var soapEnvelope = LoadServiceOrderRequest();
            
            logger.LogInformation("Parse xml.");
            var xmlDoc = XDocument.Parse(soapEnvelope);

            logger.LogInformation("Set values for xml elements.");
            xmlDoc.Descendants(NamespaceTempuri + "version").First().SetValue("1.0");
            xmlDoc.Descendants(NamespaceTempuri + "requestVersion").First().SetValue("1.3");
            xmlDoc.Descendants(NamespaceTempuri + "loginName").First().SetValue(loginName.Value.Value);
            xmlDoc.Descendants(NamespaceTempuri + "password").First().SetValue(password.Value.Value);

            var requestElement = xmlDoc.Descendants(NamespaceTempuri + "request").FirstOrDefault() 
                ?? throw new Exception("Request element not found");
            
            logger.LogInformation("Set xml OrderEntry values.");
            var registerRequest = CreateRegisterSaleOrderRequest(dynaHealthServiceOrderDto);
            requestElement.ReplaceNodes(new XCData(registerRequest.ToString()));
            
            return await SendSoapRequest(xmlDoc, "http://tempuri.org/ExecuteRequestWithLogin");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating service order XML");
            return null;
        }
    }

    private XElement CreateRegisterSaleOrderRequest(DynaHealthServiceOrderDto dto)
    {
        var registerRequest = new XElement("RegisterSaleOrderRequest",
            new XAttribute("version", "1.3"),
            new XElement("CustomerReference", dto.OrderNumber),
            new XElement("DeliveryName", dto.ShippingAddress.PersonFullName),
            new XElement("DeliveryStreet", dto.ShippingAddress.StreetName),
            new XElement("DeliveryHouseNumber", dto.ShippingAddress.HouseNumber),
            new XElement("DeliveryHouseNumberAddition", dto.ShippingAddress.HouseNumberExtension ?? ""),
            new XElement("DeliveryZipcode", dto.ShippingAddress.PostalCode),
            new XElement("DeliveryCity", dto.ShippingAddress.City),
            new XElement("DeliveryPhone", dto.ShippingAddress.PhoneFixed?.ToString() ?? ""),
            new XElement("DeliveryMobilePhone", dto.ShippingAddress.PhoneMobile?.ToString() ?? ""),
            new XElement("DeliveryEmail", dto.ShippingAddress.EmailAddress),
            new XElement("DeliveryPreferredDeliveryDate", dto.FulfillmentWishDate),
            new XElement("ListOfStockSalePackage", new XAttribute("count", "0"))
        );
        
        var saleItems = new XElement("ListOfStockSaleItem",
            new XAttribute("count", dto.ServiceOffer.ProductOffers.Count.ToString())
        );
        
        foreach (var offer in dto.ServiceOffer.ProductOffers)
        {
            var productCharacteristicId = offer.Product.ProductCharacteristics?
                .TryGetValue("ID", out var idValue) == true ? idValue.ToString() : string.Empty;

            var productPickLocation = offer.Product.ProductCharacteristics?
                .TryGetValue("PickLocation", out var pickLocationValue) == true ? pickLocationValue.ToString() : string.Empty;
            
            saleItems.Add(new XElement("StockSaleItem",
                new XElement("ID", productCharacteristicId),
                new XElement("ReferenceID", offer.Product.SKU),
                new XElement("Quantity", "1"),
                new XElement("PickLocationGroups", productPickLocation),
                new XElement("Measurements",
                    new XElement("Weight", "1.0"),
                    new XElement("Volume", ""),
                    new XElement("Length", "0.3"),
                    new XElement("Width", "0.3"),
                    new XElement("Height", "0.2")
                )
            ));
        }
        
        registerRequest.Add(saleItems);
        
        registerRequest.Add(new XElement("ListOfOrderReference",
            new XAttribute("count", "1"),
            new XElement("OrderReference",
                new XElement("Name", "B2BCustomerRef"),
                new XElement("Value", dto.CustomerB2B.Name)
            )
        ));

        if (!string.IsNullOrEmpty(dto.AdditionalServiceCode))
        {
            registerRequest.Add(new XElement("ListOfAdditionalService",
                new XAttribute("count", "1"),
                new XElement("AdditionalService",
                    new XElement("AdditionalServiceCode", dto.AdditionalServiceCode)
                )
            ));
        }
        
        registerRequest.Add(new XElement("Collo", "1"));
        return registerRequest;
    }

    private string? ParseInitialOrderResponse(XDocument xml)
    {
        var cdataContent = xml.Descendants()
            .Where(e => e.Name.LocalName == "ExecuteRequestWithLoginResult")
            .SelectMany(e => e.Elements())
            .Skip(1)
            .FirstOrDefault()?.Value;
        
        if (string.IsNullOrWhiteSpace(cdataContent))
        {
            throw new Exception("No CDATA content found in initial response");
        }

        var innerXml = XDocument.Parse(cdataContent);
        return innerXml.Descendants("OrderID").FirstOrDefault()?.Value;
    }

    public async Task<string?> RetrieveOrderStatus(string orderId)
    {
        logger.LogInformation("Retrieve order details for background job.");
        var retrieveResponse = await RetrieveOrderDetails(orderId);

        if (retrieveResponse != null)
        {
            var responseDto = ParseRetrieveOrderResponse(retrieveResponse);
            logger.LogInformation("Successfully retrieved order details.");
            return responseDto.DeliveryResult;
        }
        logger.LogInformation("Failed to retrieve order details.");
        return null;
    }
    private async Task<XDocument?> RetrieveOrderDetails(string orderId)
    {
        try
        {
            logger.LogInformation("Creating retrieve order request for order ID: {OrderId}", orderId);
            
            var client = new SecretClient(new Uri(_vaultOptions.VaultUri), new DefaultAzureCredential());
            var password = await client.GetSecretAsync(_vaultOptions.DynaHealthPassword);
            var loginName = await client.GetSecretAsync(_vaultOptions.DynaHealthLoginName);

            var retrieveRequest = new XElement("RetrieveSaleOrderRequest",
                new XAttribute("version", "1.0"),
                new XElement("StockID", "103"),
                new XElement("OrderID", orderId)
            );

            var soapRequest = new XDocument(
                new XElement(NamespaceSoap + "Envelope",
                    new XAttribute(XNamespace.Xmlns + "soap", NamespaceSoap),
                    new XElement(NamespaceSoap + "Body",
                        new XElement(NamespaceTempuri + "ExecuteRequestWithLogin",
                            new XElement(NamespaceTempuri + "version", "1.0"),
                            new XElement(NamespaceTempuri + "loginName", loginName.Value.Value),
                            new XElement(NamespaceTempuri + "password", password.Value.Value),
                            new XElement(NamespaceTempuri + "functionalityName", "ServiceStockRetrieveSaleOrder"),
                            new XElement(NamespaceTempuri + "requestVersion", "1.0"),
                            new XElement(NamespaceTempuri + "request", new XCData(retrieveRequest.ToString()))
                        )
                    )
                )
            );

            return await SendSoapRequest(soapRequest, "http://tempuri.org/ExecuteRequestWithLogin");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving order details");
            return null;
        }
    }

    private DynaHealthResponseDto ParseRetrieveOrderResponse(XDocument xml)
    {
        var cdataContent = xml.Descendants()
            .Where(e => e.Name.LocalName == "ExecuteRequestWithLoginResult")
            .SelectMany(e => e.Elements())
            .Skip(1)
            .FirstOrDefault()?.Value;
        
        if (string.IsNullOrWhiteSpace(cdataContent))
        {
            logger.LogWarning("No CDATA content found in retrieve order response");
            return CreateErrorResponse();
        }

        try
        {
            var innerXml = XDocument.Parse(cdataContent);
            var trackAndTraceUrl = innerXml.Descendants("TrackAndTraceUrl").FirstOrDefault()?.Value;
            var deliveryResult = innerXml.Descendants("DeliveryResult").FirstOrDefault()?.Value;
            
            logger.LogInformation("Retrieved TrackAndTraceUrl: {TrackAndTraceUrl}", trackAndTraceUrl);
            
            return new DynaHealthResponseDto
            {
                TrackAndTraceUrl = trackAndTraceUrl,
                OrderId = null,
                ResponseCode = string.IsNullOrEmpty(trackAndTraceUrl) ? 2 : 0,
                DeliveryResult = deliveryResult
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error parsing retrieve order response");
            return CreateErrorResponse();
        }
    }

    private async Task<XDocument?> SendSoapRequest(XDocument xmlDoc, string soapAction)
    {
        try
        {
            logger.LogInformation("Preparing HTTP request message.");
            
            var request = new HttpRequestMessage
            {
                RequestUri = new Uri(_options.SoapEndpoint),
                Method = HttpMethod.Post,
                Content = new StringContent(xmlDoc.ToString(), Encoding.UTF8, "text/xml")
            };
            
            request.Headers.Clear();
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml"));
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("text/xml");
            request.Headers.Add("SOAPAction", soapAction);
            
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("deflate"));

            logger.LogInformation("Sending HTTP SOAP request to DynaHealth.");
            
            var response = await httpClient.SendAsync(request);
            var contentEncoding = response.Content.Headers.ContentEncoding.ToString()?.ToLower();
        
            if (contentEncoding != null && (contentEncoding.Contains("gzip") || contentEncoding.Contains("deflate")))
            {
                logger.LogInformation("Response contains compressed content.");
                await using var stream = await response.Content.ReadAsStreamAsync();
                await using var decompressedStream = new GZipStream(stream, CompressionMode.Decompress);
                using var reader = new StreamReader(decompressedStream, Encoding.UTF8);
                var decompressedResponse = await reader.ReadToEndAsync();
                return XDocument.Parse(decompressedResponse);
            }

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadAsStringAsync();
                return XDocument.Parse(result);
            }

            logger.LogWarning("SOAP request failed with status code: {StatusCode}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending SOAP request");
            return null;
        }
    }

    private string LoadServiceOrderRequest()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "Nodi.Shared.Infrastructure.DynaHealth.ServiceOrderRequest.xml"; 

        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            throw new FileNotFoundException("Embedded resource not found: " + resourceName);
        }

        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }
}