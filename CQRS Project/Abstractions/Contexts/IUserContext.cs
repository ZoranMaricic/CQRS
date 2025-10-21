namespace Nodi.Shared.Abstractions.Contexts;

public interface IUserContext
{
    Guid RequestId { get; }
    Guid CorrelationId { get; }
    string TraceId { get; }
    string IpAddress { get; }
    string UserAgent { get; }
    string ApiVersion { get; }
    IIdentityContext Identity { get; }
    ClientType ClientType { get; }
    Guid? UserId { get; }
    Guid GetUserIdOrThrow { get; }
    string GetUserTypeLabel { get; }
}