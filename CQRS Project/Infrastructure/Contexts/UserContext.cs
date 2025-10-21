using Microsoft.AspNetCore.Http;
using Nodi.Shared.Abstractions.Contexts;
using Nodi.Shared.Infrastructure.Api;

namespace Nodi.Shared.Infrastructure.Contexts;

public class UserContext : IUserContext
{
    public Guid RequestId { get; } = Guid.NewGuid();
    public Guid CorrelationId { get; }
    public string TraceId { get; }
    public string? IpAddress { get; }
    public string? UserAgent { get; }
    public IIdentityContext Identity { get; }
    public ClientType ClientType { get; }
    public Guid? UserId => Identity.UserId;
    public string? ApiVersion { get; }
    public Guid GetUserIdOrThrow => UserId ?? throw new Exception("User id or client id is null");
    public string GetUserTypeLabel { get; }

    public UserContext() : this(Guid.NewGuid(), $"{Guid.NewGuid():N}", null)
    {
    }

    public UserContext(HttpContext context) : this(context.TryGetCorrelationId(), context.TraceIdentifier,
        new IdentityContext(context.User), context.GetUserIpAddress(),
        context.Request.Headers["user-agent"], context.Request.Headers["client"],
        context.Request.Headers["x-api-version"])
    {
    }

    public UserContext(Guid? correlationId, string traceId, IIdentityContext? identity = null, string? ipAddress = null,
        string? userAgent = null, string? client = null, string? apiVersion = null)
    {
        CorrelationId = correlationId ?? Guid.NewGuid();
        TraceId = traceId;
        Identity = identity ?? IdentityContext.Empty;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        ApiVersion = apiVersion;

        Enum.TryParse<ClientType>(client, out var clientEnum);
        ClientType = clientEnum;
        
        GetUserTypeLabel = ClientType switch
        {
            ClientType.Admin => "Admin",
            ClientType.CustomerB2B => "CustomerB2B",
            ClientType.CustomerB2C => "CustomerB2C",
            _ => throw new NotImplementedException(),
        };
    }

    public static IUserContext Empty => new UserContext();
}