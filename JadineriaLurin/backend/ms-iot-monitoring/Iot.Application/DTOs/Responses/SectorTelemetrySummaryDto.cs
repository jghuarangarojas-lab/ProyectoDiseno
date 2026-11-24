namespace Iot.Application.DTOs.Responses;

public sealed record SectorTelemetrySummaryDto
{
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public decimal HumedadSuelo { get; init; }
    public decimal TemperaturaAire { get; init; }
    public decimal HumedadAire { get; init; }
    public int LecturasConsecutivas { get; init; }
    public int BateriaSensores { get; init; }
    public string EstadoConexion { get; init; } = string.Empty;
    public decimal UmbralHumedadMinima { get; init; }
}
