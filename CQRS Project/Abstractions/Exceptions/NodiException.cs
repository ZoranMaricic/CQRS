namespace Nodi.Shared.Abstractions.Exceptions;

public class NodiException :  Exception
{
    protected NodiException(string message) : base(message)
    {
    }
}