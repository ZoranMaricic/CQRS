using Nodi.Shared.Abstractions.InterCares.Dto;

namespace Nodi.Shared.Abstractions.InterCares;

public interface IInterCaresService
{
    Task<InterCaresResponseDto?> PlaceOrder(InterCaresServiceOrderDto interCaresServiceOrderDto);
    Task<InterCaresResponseDto?> CreateLocation(InterCaresLocationDto interCaresLocationDto);
    Task<InterCaresResponseDto?> CreateInstalledProduct(InterCaresInstalledProductDto interCaresInstalledProductDto);
}