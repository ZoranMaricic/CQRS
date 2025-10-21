using Nodi.Shared.Abstractions.Time;

namespace Nodi.Shared.Infrastructure.Time;

public class UtcClock : IClock
{
    public DateTime UtcNow() => DateTime.UtcNow;
}

public static class StaticUtcClock
{
    public static DateTime UtcNow => DateTime.UtcNow;
}