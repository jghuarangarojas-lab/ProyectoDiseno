namespace Irrigation.Application.DTOs.Responses;

public sealed record SectorRiegoDto
{
    public Guid Id { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string NombreSector { get; init; } = string.Empty;
    public int DuracionDefectoSegundos { get; init; }
    public string Estado { get; init; } = string.Empty;
    public DateTime? FechaInicioRiegoActual { get; init; }
    public DateTime? FechaFinProgramadaActual { get; init; }
    public int SegundosRestantes { get; init; }
    public bool BloqueadoManual { get; init; }
    public Guid? OrdenActualId { get; init; }
    public string? OrigenActual { get; init; }
    public bool AckAperturaRecibido { get; init; }
}
