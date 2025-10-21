namespace Nodi.Shared.Abstractions.Queries;


public abstract class PagedQuery : IPagedQuery
{
    public int Page { get; set; }
    public int Size { get; set; }
    public string OrderBy { get; set; }
    public string SortOrder { get; set; }
    public Dictionary<string, string>? Filters { get; set; } = new();
}
    
public abstract class PagedQuery<T> : PagedQuery, IPagedQuery<Paged<T>>
{
}