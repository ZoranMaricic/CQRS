using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Dtos.Clients;

public record GetClient(Guid ClientId) : IQuery<GetClientResult?>
{
    
}

public record GetClientResult
{
    public string Name { get; set; } = string.Empty;
    public string StreetName { get; set; } = string.Empty;
    public string HouseNumber { get; set; } = string.Empty;
    public string HouseNumberExtension { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PhoneFixed { get; set; } = string.Empty;
    public string PhoneMobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}