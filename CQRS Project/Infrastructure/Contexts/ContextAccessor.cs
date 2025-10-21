using Nodi.Shared.Abstractions.Contexts;

namespace Nodi.Shared.Infrastructure.Contexts;

public sealed class ContextAccessor
{
    private static readonly AsyncLocal<ContextHolder> Holder = new();

    public IUserContext UserContext
    {
        get => Holder.Value?.UserContext;
        set
        {
            var holder = Holder.Value;
            if (holder != null)
            {
                holder.UserContext = null;
            }

            if (value != null)
            {
                Holder.Value = new ContextHolder {UserContext = value};
            }
        }
    }

    private class ContextHolder
    {
        public IUserContext UserContext;
    }
}