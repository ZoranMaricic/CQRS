using Nodi.Shared.Abstractions.DynaHealth.Dto;

namespace Nodi.Shared.Abstractions.DynaHealth;

public interface IDynaHealthService
{
    Task<DynaHealthResponseDto> PlaceOrder(DynaHealthServiceOrderDto dynaHealthServiceOrderDto);
    Task<string?> RetrieveOrderStatus(string orderId);
}