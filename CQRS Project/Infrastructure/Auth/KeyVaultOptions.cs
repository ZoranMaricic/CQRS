
namespace Nodi.Shared.Infrastructure.Auth;

public class KeyVaultOptions
{
    public string VaultUri { get; set; } = null!;
    public string DynaHealthLoginName { get; set; } = null!;
    public string DynaHealthPassword { get; set; } = null!;
    public string InterCaresClientId { get; set; } = null!;
    public string InterCaresClientSecret { get; set; } = null!;
    public string ExactOnlineAccessToken { get; set; } = null!;
    public string ExactOnlineRefreshToken { get; set; } = null!;
    public string ExactOnlineClientId { get; set; } = null!;
    public string ExactOnlineClientSecret { get; set; } = null!;
}