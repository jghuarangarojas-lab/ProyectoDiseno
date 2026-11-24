using Irrigation.Application.DTOs.Responses;

namespace Irrigation.Application.Interfaces.Realtime;

public interface IIrrigationRealtimeNotifier
{
    Task NotifyCountdownAsync(SectorCountdownDto countdown, CancellationToken cancellationToken = default);

    Task NotifyHardwareAckAsync(HardwareAckEventDto ack, CancellationToken cancellationToken = default);

    Task NotifyPumpProtectionAlertAsync(PumpAlertDto alert, CancellationToken cancellationToken = default);
}
