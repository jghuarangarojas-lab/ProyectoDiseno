namespace Irrigation.Application.DTOs.Responses;

/// <summary>
/// Resultado de una solicitud de riego. Conserva el campo `id` que consume ms-iot.
/// </summary>
public sealed record OrderRequestResultDto
{
    public Guid Id { get; init; }
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string EstadoSector { get; init; } = string.Empty;
    public string EstadoOrden { get; init; } = string.Empty;
    public int SegundosRestantes { get; init; }
    public string Origen { get; init; } = string.Empty;
}
