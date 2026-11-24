using Iot.Application.DTOs.Responses;

namespace Iot.Application.Interfaces.Realtime;

/// <summary>Eventos SignalR consumidos por el tablero en tiempo real.</summary>
public interface IIotRealtimeNotifier
{
    Task ReceiveTelemetryUpdateAsync(LecturaTelemetricaDto telemetry, CancellationToken cancellationToken = default);

    Task ReceiveSensorOfflineAlertAsync(SensorAlertDto alert, CancellationToken cancellationToken = default);

    Task ReceiveLowBatteryAlertAsync(SensorAlertDto alert, CancellationToken cancellationToken = default);

    Task ReceiveThresholdTriggeredAsync(TriggerEventDto trigger, CancellationToken cancellationToken = default);
}
