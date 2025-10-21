namespace Nodi.Shared.Abstractions.DynaHealth.Dto;

public class DynaHealthResponseDto
{
    public string? OrderId { get; set; }
    public string? TrackAndTraceUrl { get; set; }
    public int ResponseCode { get; set; }
    public string? DeliveryResult { get; set; }
}