using Irrigation.Application.DTOs.Requests;
using Irrigation.Application.DTOs.Responses;
using Irrigation.Application.Messaging;

namespace Irrigation.Application.Interfaces.Services;

/// <summary>
/// Casos de uso del nuevo modelo de riego: sectores, bomba, órdenes, ACKs y watchdog.
/// </summary>
public interface IIrrigationControlService
{
    Task<IReadOnlyList<SectorRiegoDto>> GetSectorsAsync(CancellationToken cancellationToken = default);

    Task<SectorRiegoDto> CreateSectorAsync(CreateSectorRiegoDto dto, CancellationToken cancellationToken = default);

    Task<OrderRequestResultDto> TriggerAutomaticAsync(TriggerAutoIrrigationDto dto, CancellationToken cancellationToken = default);

    Task<OrderRequestResultDto> TriggerManualAsync(
        TriggerManualIrrigationDto dto,
        Guid? usuarioId,
        CancellationToken cancellationToken = default);

    Task StopSectorAsync(Guid sectorId, string motivo, CancellationToken cancellationToken = default);

    Task ToggleMaintenanceLockAsync(Guid sectorId, bool bloquear, CancellationToken cancellationToken = default);

    Task<PumpStatusDto> GetPumpAsync(CancellationToken cancellationToken = default);

    Task<PumpStatusDto> UpdatePumpConfigAsync(PumpConfigUpdateDto dto, CancellationToken cancellationToken = default);

    Task EmergencyStopAsync(CancellationToken cancellationToken = default);

    Task ResetEmergencyAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrdenRiegoDto>> GetOrdersAsync(
        Guid? sectorId,
        string? origen,
        string? estado,
        int limit,
        CancellationToken cancellationToken = default);

    Task HandleValveAckAsync(ValveAckMessage ack, CancellationToken cancellationToken = default);

    Task RunScheduledChecksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Cierre preventivo de órdenes huérfanas tras un reinicio abrupto: una
    /// válvula pudo quedar abierta aunque se perdiera su estado en memoria.
    /// </summary>
    Task ReconcileOnStartupAsync(CancellationToken cancellationToken = default);
}
