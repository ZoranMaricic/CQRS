namespace Nodi.Shared.Infrastructure.Swagger;

public class AzureAdB2COptions
{
    public string Instance { get; set; } = null!;
    public string Domain { get; set; } = null!;
    public string ClientId { get; set; } = null!;
    public string SignedOutCallbackPath { get; set; } = null!;
    public string SignUpSignInPolicyId { get; set; } = null!;
    public string TenantId { get; set; } = null!;
    public string Scopes { get; set; } = null!;
    public string ClientSecret { get; set; } = null!;
}