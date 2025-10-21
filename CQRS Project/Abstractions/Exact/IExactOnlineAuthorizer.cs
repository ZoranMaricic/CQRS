
namespace Nodi.Shared.Abstractions.Exact;

public interface IExactOnlineAuthorizer
{
    Task<(string, string)> SendAsync(bool isSendingFirstTime);
    Task StoreTokensToKeyVault(string accessToken, string refreshToken);
    Task ConvertAuthCodeToTokens(string authorizationCode, string redirectUri);
}