using System.Security.Claims;
using Nodi.Shared.Abstractions.Contexts;

namespace Nodi.Shared.Infrastructure.Contexts;

public class IdentityContext : IIdentityContext
{
    public bool IsAuthenticated { get; }
    public Guid? UserId { get; }
    public IReadOnlyList<string> Role { get; } = new List<string>();
    public Dictionary<string, IEnumerable<string>> Claims { get; }

    private IdentityContext()
    {
    }

    public IdentityContext(Guid? id)
    {
        UserId = id;
        IsAuthenticated = id.HasValue;
    }

    public IdentityContext(ClaimsPrincipal principal)
    {
        if (principal?.Identity is null || string.IsNullOrWhiteSpace(principal.Identity.Name))
        {
            return;
        }
            
        IsAuthenticated = principal.Identity?.IsAuthenticated is true;
        UserId = IsAuthenticated ? Guid.Parse(principal.Identity.Name) : Guid.Empty;
        Role = principal.Claims.Where(x => x.Type == ClaimTypes.Role).Select(r => r.Value).ToList();
        Claims = principal.Claims.GroupBy(x => x.Type)
            .ToDictionary(x => x.Key, x => x.Select(c => c.Value.ToString()));
    }
        
    public static IIdentityContext Empty => new IdentityContext();
}