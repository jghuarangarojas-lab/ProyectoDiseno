using MsInventory.Domain.Events;

namespace MsInventory.Application.Abstractions;

/// <summary>Contrato de notificaciones push hacia la SPA mediante SignalR.</summary>
public interface IInventoryAlertNotifier
{
    Task NotifyLowStockAsync(LowStockDetectedEvent domainEvent, CancellationToken cancellationToken = default);
    Task NotifyExpirationAsync(ExpirationDetectedEvent domainEvent, CancellationToken cancellationToken = default);
}
