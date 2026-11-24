namespace Irrigation.Application.DTOs.Requests;

public sealed record ToggleMaintenanceLockDto
{
    public bool Bloquear { get; init; }
}
