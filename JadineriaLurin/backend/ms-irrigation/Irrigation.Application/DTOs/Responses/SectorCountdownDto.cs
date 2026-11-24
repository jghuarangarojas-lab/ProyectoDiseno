namespace Irrigation.Application.DTOs.Responses;

public sealed record SectorCountdownDto
{
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public int SegundosRestantes { get; init; }
    public int TotalSegundos { get; init; }
    public string Origen { get; init; } = string.Empty;
    public Guid OrdenRiegoId { get; init; }
    public DateTime? FechaFinProgramadaActual { get; init; }
}
