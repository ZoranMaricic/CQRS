namespace Nodi.Shared.Abstractions.Queries;

public interface IPagedQuery : IQuery
{
    int Page { get; set; }
    int Size { get; set; }
}
    
public interface IPagedQuery<T> : IPagedQuery, IQuery<T>
{
}