using Iot.Domain.Entities;

namespace Iot.Application.DTOs.Responses;

/// <summary>
/// DTO de lectura. Expone el contrato nuevo y los nombres legacy para no
/// romper los mosaicos del frontend existente.
/// </summary>
public sealed record LecturaTelemetricaDto
{
    public Guid Id { get; init; }
    public Guid DispositivoId { get; init; }
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string DeviceCode { get; init; } = string.Empty;
    public decimal HumedadSuelo { get; init; }
    public decimal TemperaturaAire { get; init; }
    public decimal HumedadAire { get; init; }
    public int NivelBateriaPorcentaje { get; init; }
    public decimal VoltajeBateria { get; init; }
    public DateTime Timestamp { get; init; }

    // Alias legacy
    public double HumidityPercentage { get; init; }
    public double TemperatureCelsius { get; init; }
    public DateTime RecordedAtUtc { get; init; }

    public static LecturaTelemetricaDto From(
        TelemetryRecord record,
        string? codigoSector = null)
    {
        return new LecturaTelemetricaDto
        {
            Id = record.Id,
            DispositivoId = record.DispositivoId,
            SectorId = record.SectorId,
            CodigoSector = codigoSector ?? string.Empty,
            DeviceCode = record.DeviceCode,
            HumedadSuelo = record.HumedadSuelo,
            TemperaturaAire = (decimal)record.TemperatureCelsius,
            HumedadAire = record.HumedadAire,
            NivelBateriaPorcentaje = record.NivelBateriaPorcentaje,
            VoltajeBateria = (decimal)record.VoltajeBateria,
            Timestamp = record.Timestamp,
            HumidityPercentage = record.HumidityPercentage,
            TemperatureCelsius = record.TemperatureCelsius,
            RecordedAtUtc = record.RecordedAtUtc
        };
    }
}
