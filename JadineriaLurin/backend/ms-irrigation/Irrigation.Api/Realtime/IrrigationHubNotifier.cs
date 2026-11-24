using Irrigation.Api.Hubs;
using Irrigation.Application.DTOs.Responses;
using Irrigation.Application.Interfaces.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace Irrigation.Api.Realtime;

public sealed class IrrigationHubNotifier : IIrrigationStateNotifier, IIrrigationRealtimeNotifier
{
    public const string UpdateMethodName = "irrigationUpdated";
    public const string CountdownMethodName = "ReceiveIrrigationCountdown";
    public const string HardwareAckMethodName = "ReceiveHardwareAck";
    public const string PumpAlertMethodName = "ReceivePumpProtectionAlert";

    private readonly IHubContext<IrrigationHub> _hubContext;
    private readonly ILogger<IrrigationHubNotifier> _logger;

    public IrrigationHubNotifier(IHubContext<IrrigationHub> hubContext, ILogger<IrrigationHubNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyStateChangedAsync(IrrigationActionDto action, CancellationToken cancellationToken = default)
    {
        var groups = new[]
        {
            IrrigationHub.DeviceGroup(action.DeviceId),
            IrrigationHub.DashboardGroup
        };

        await _hubContext.Clients.Groups(groups).SendAsync(UpdateMethodName, action, cancellationToken);

        _logger.LogDebug(
            "Actualización de la acción {ActionId} emitida a los grupos {Groups}",
            action.Id,
            string.Join(", ", groups));
    }

    public async Task NotifyCountdownAsync(SectorCountdownDto countdown, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.SendAsync(CountdownMethodName, countdown, cancellationToken);
        _logger.LogDebug("Countdown de {CodigoSector} emitido", countdown.CodigoSector);
    }

    public async Task NotifyHardwareAckAsync(HardwareAckEventDto ack, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.SendAsync(HardwareAckMethodName, ack, cancellationToken);
        _logger.LogDebug("ACK de hardware {ActionAck} de {CodigoSector} emitido", ack.ActionAck, ack.CodigoSector);
    }

    public async Task NotifyPumpProtectionAlertAsync(PumpAlertDto alert, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.SendAsync(PumpAlertMethodName, alert, cancellationToken);
        _logger.LogWarning("Alerta de bomba {TipoAlerta} emitida: {Motivo}", alert.TipoAlerta, alert.Motivo);
    }
}
