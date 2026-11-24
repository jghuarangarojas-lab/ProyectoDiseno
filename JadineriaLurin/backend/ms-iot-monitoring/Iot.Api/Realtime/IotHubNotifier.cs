using Iot.Api.Hubs;
using Iot.Application.DTOs.Responses;
using Iot.Application.Interfaces.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace Iot.Api.Realtime;

public sealed class IotHubNotifier : IIotStateNotifier, IIotRealtimeNotifier
{
    public const string DeviceUpdatedMethod = "deviceUpdated";
    public const string TelemetryReceivedMethod = "telemetryReceived";
    public const string AlertRaisedMethod = "alertRaised";
    public const string AlertResolvedMethod = "alertResolved";

    public const string ReceiveTelemetryUpdateMethod = "ReceiveTelemetryUpdate";
    public const string ReceiveSensorOfflineAlertMethod = "ReceiveSensorOfflineAlert";
    public const string ReceiveLowBatteryAlertMethod = "ReceiveLowBatteryAlert";
    public const string ReceiveThresholdTriggeredMethod = "ReceiveThresholdTriggered";

    private readonly IHubContext<IotHub> _hubContext;
    private readonly ILogger<IotHubNotifier> _logger;

    public IotHubNotifier(IHubContext<IotHub> hubContext, ILogger<IotHubNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public Task NotifyDeviceUpdatedAsync(IotDeviceDto device, CancellationToken cancellationToken = default)
    {
        return PublishAsync(DeviceUpdatedMethod, device, device.DeviceCode, cancellationToken);
    }

    public Task NotifyTelemetryReceivedAsync(TelemetryRecordDto telemetry, CancellationToken cancellationToken = default)
    {
        return PublishAsync(TelemetryReceivedMethod, telemetry, telemetry.DeviceCode, cancellationToken);
    }

    public Task NotifyAlertRaisedAsync(DeviceAlertDto alert, CancellationToken cancellationToken = default)
    {
        return PublishAsync(AlertRaisedMethod, alert, alert.DeviceCode, cancellationToken);
    }

    public Task NotifyAlertResolvedAsync(DeviceAlertDto alert, CancellationToken cancellationToken = default)
    {
        return PublishAsync(AlertResolvedMethod, alert, alert.DeviceCode, cancellationToken);
    }

    public Task ReceiveTelemetryUpdateAsync(
        LecturaTelemetricaDto telemetry,
        CancellationToken cancellationToken = default)
    {
        return PublishAsync(ReceiveTelemetryUpdateMethod, telemetry, telemetry.DeviceCode, cancellationToken);
    }

    public Task ReceiveSensorOfflineAlertAsync(
        SensorAlertDto alert,
        CancellationToken cancellationToken = default)
    {
        return PublishAsync(ReceiveSensorOfflineAlertMethod, alert, alert.CodigoNodo, cancellationToken);
    }

    public Task ReceiveLowBatteryAlertAsync(
        SensorAlertDto alert,
        CancellationToken cancellationToken = default)
    {
        return PublishAsync(ReceiveLowBatteryAlertMethod, alert, alert.CodigoNodo, cancellationToken);
    }

    public Task ReceiveThresholdTriggeredAsync(
        TriggerEventDto trigger,
        CancellationToken cancellationToken = default)
    {
        return PublishDashboardAsync(ReceiveThresholdTriggeredMethod, trigger, cancellationToken);
    }

    private async Task PublishAsync<T>(
        string methodName,
        T payload,
        string deviceCode,
        CancellationToken cancellationToken)
    {
        var groups = new[]
        {
            IotHub.DeviceGroup(deviceCode),
            IotHub.DashboardGroup
        };

        await _hubContext.Clients.Groups(groups).SendAsync(methodName, payload, cancellationToken);

        _logger.LogDebug(
            "Evento '{MethodName}' del dispositivo '{DeviceCode}' emitido a los grupos {Groups}",
            methodName,
            deviceCode,
            string.Join(", ", groups));
    }

    private async Task PublishDashboardAsync<T>(
        string methodName,
        T payload,
        CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(IotHub.DashboardGroup).SendAsync(methodName, payload, cancellationToken);

        _logger.LogDebug("Evento '{MethodName}' emitido al tablero", methodName);
    }
}
