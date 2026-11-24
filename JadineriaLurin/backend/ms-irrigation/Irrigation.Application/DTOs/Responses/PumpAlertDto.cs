namespace Irrigation.Application.DTOs.Responses;

public sealed record PumpAlertDto
{
    public string TipoAlerta { get; init; } = string.Empty;
    public string Motivo { get; init; } = string.Empty;
    public Guid? SectorId { get; init; }
    public string? CodigoSector { get; init; }
    public DateTime FechaUtc { get; init; }
}
