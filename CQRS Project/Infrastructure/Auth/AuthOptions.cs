namespace Nodi.Shared.Infrastructure.Auth;

public class AuthOptions
{
    public string AADIssuer { get; set; }
    public string B2CIssuer { get; set; }
    public string B2CAuthority { get; set; }
    public string B2CAudience { get; set; }
    public string AADAuthority { get; set; }
    public string AADAudience { get; set; }
}