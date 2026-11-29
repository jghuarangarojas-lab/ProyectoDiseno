using Iot.Application.DTOs.Requests;
using Iot.Application.DTOs.Responses;
using Iot.Domain.Entities;

namespace Iot.Application.Interfaces.Services;

/// <summary>Casos de uso del tablero telemétrico y del watchdog IoT.</summary>
public interface IIotMonitoringService
{
    Task<IReadOnlyList<DispositivoEsp32Dto>> GetDevicesAsync(
        string? sectorId,
        string? estado,
        CancellationToken cancellationToken = default);

    Task<DispositivoEsp32Dto> CreateDeviceAsync(
        CreateDispositivoDto dto,
        CancellationToken cancellationToken = default);

    Task<DispositivoEsp32Dto> ToggleActiveAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LecturaTelemetricaDto>> GetHistoryAsync(
        Guid? sectorId,
        DateTime? desde,
        DateTime? hasta,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SectorTelemetrySummaryDto>> GetLatestBySectorAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReglaUmbralSectorDto>> GetThresholdsAsync(
        CancellationToken cancellationToken = default);

    Task<ReglaUmbralSectorDto> UpdateThresholdAsync(
        Guid sectorId,
        UpdateUmbralSectorDto dto,
        CancellationToken cancellationToken = default);

    Task ProcessEsp32TelemetryAsync(
        Esp32TelemetryPayload payload,
        string? topicSectorCode,
        CancellationToken cancellationToken = default);

    Task MarkOfflineAsync(
        IotDevice device,
        string reason,
        TimeSpan offlineThreshold,
        CancellationToken cancellationToken = default);
}
