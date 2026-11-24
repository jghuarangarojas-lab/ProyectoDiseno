using Iot.Domain.Entities;
using Iot.Domain.Enums;

namespace Iot.Application.DTOs.Responses;

/// <summary>Dispositivo ESP32 con su última lectura y estado telemétrico.</summary>
public sealed record DispositivoEsp32Dto
{
    public Guid Id { get; init; }
    public string MacAddress { get; init; } = string.Empty;
    public string CodigoNodo { get; init; } = string.Empty;
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string IpLocal { get; init; } = string.Empty;
    public int NivelBateriaPorcentaje { get; init; }
    public decimal VoltajeBateria { get; init; }
    public string EstadoConexion { get; init; } = string.Empty;
    public DateTime? UltimaConexion { get; init; }
    public bool Activo { get; init; }
    public LecturaTelemetricaDto? UltimaLectura { get; init; }

    // Alias legacy
    public string DeviceCode { get; init; } = string.Empty;
    public string CurrentSectorArea { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int BatteryPercentage { get; init; }
    public bool IsBatteryLow { get; init; }
    public DateTime? LastSeenAtUtc { get; init; }
    public DateTime? LastIrrigationRequestedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
    public BotanicalThresholdDto? Threshold { get; init; }

    public static DispositivoEsp32Dto From(
        IotDevice device,
        LecturaTelemetricaDto? ultimaLectura = null)
    {
        return new DispositivoEsp32Dto
        {
            Id = device.Id,
            MacAddress = device.MacAddress,
            CodigoNodo = device.DeviceCode,
            SectorId = device.SectorId,
            CodigoSector = string.IsNullOrWhiteSpace(device.CodigoSector)
                ? device.CurrentSectorArea
                : device.CodigoSector,
            IpLocal = device.IpLocal,
            NivelBateriaPorcentaje = device.BatteryPercentage,
            VoltajeBateria = device.VoltajeBateria,
            EstadoConexion = device.EstadoConexion.ToString(),
            UltimaConexion = device.UltimaConexion,
            Activo = device.Activo,
            UltimaLectura = ultimaLectura,
            DeviceCode = device.DeviceCode,
            CurrentSectorArea = device.CurrentSectorArea,
            Status = device.Status.ToString(),
            BatteryPercentage = device.BatteryPercentage,
            IsBatteryLow = device.IsBatteryLow,
            LastSeenAtUtc = device.LastSeenAtUtc,
            LastIrrigationRequestedAtUtc = device.LastIrrigationRequestedAtUtc,
            UpdatedAtUtc = device.UpdatedAtUtc,
            Threshold = device.Threshold is null ? null : BotanicalThresholdDto.From(device.Threshold)
        };
    }
}
