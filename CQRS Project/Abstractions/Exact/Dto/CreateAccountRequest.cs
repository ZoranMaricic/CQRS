namespace Nodi.Shared.Abstractions.Exact.Dto;

public class CreateAccountRequest
{
    public string Name { get; set; }
    public string AddressLine1 { get; set; }
    public string Postcode { get; set; }
    public string City { get; set; }
    public string Country { get; set; } = "NL";
    public string Status { get; set; } = "C";
    public int? Phone { get; set; }
    public string Email { get; set; }
}