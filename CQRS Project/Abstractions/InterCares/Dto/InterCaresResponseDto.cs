namespace Nodi.Shared.Abstractions.InterCares.Dto;

public class InterCaresResponseDto
{
    public string Id { get; set; }
    public bool Success { get; set; }
    public List<string> Errors { get; set; } = new();
}