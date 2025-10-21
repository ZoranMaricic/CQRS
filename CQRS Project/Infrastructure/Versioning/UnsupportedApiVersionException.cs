using Nodi.Shared.Abstractions.Exceptions;

namespace Nodi.Shared.Infrastructure.Versioning;

public class UnsupportedApiVersionException() : NodiException("This API version is not supported anymore.");