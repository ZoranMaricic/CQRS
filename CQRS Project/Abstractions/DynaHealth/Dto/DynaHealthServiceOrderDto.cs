namespace Nodi.Shared.Abstractions.DynaHealth.Dto;

public class DynaHealthServiceOrderDto
{
    public string OrderNumber { get; set; }
    public string OrderKind { get; set; } = string.Empty;
    public string? AdditionalServiceCode { get; set; }
    public string? FulfillmentWishDate { get; set; }
    public string? FulfillmentNote { get; set; }
    public bool SmsEta { get; set; }
    public ServiceOfferDto ServiceOffer { get; set; } = new ();
    public CustomerB2BDto CustomerB2B { get; set; } = new ();
    public ShippingAddressDto ShippingAddress { get; set; } = new ();
}

public class ShippingAddressDto
{
    public string PersonFullName { get; set; }
    public string StreetName { get; set; }
    public int HouseNumber { get; set; }
    public string? HouseNumberExtension { get; set; }
    public string PostalCode { get; set; }
    public string City { get; set; }
    public int? PhoneFixed { get; set; }
    public int? PhoneMobile { get; set; }
    public string EmailAddress { get; set; }
}
public class CustomerB2BDto
{
    public string Name { get; set; }
}
public class ServiceOfferDto
{
    public List<ProductOfferDto> ProductOffers { get; set; } = new ();
}

public class ProductOfferDto
{
    public ProductDto Product { get; set; }
}

public class ProductDto
{
    public string SKU { get; set; } = string.Empty;
    public string? Description { get; set; } = string.Empty;
    public IDictionary<string, object>? ProductCharacteristics { get; set; }
}
