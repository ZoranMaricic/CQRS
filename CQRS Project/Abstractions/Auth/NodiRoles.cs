namespace Nodi.Shared.Abstractions.Auth;

public class NodiRoles
{
    public const string Admin = "Admin";
    public const string CustomerB2C = "CustomerB2C";
    public const string CustomerB2B = "CustomerB2B";

    public static readonly IReadOnlySet<string> Roles = new HashSet<string> { Admin, CustomerB2B, CustomerB2C };
}