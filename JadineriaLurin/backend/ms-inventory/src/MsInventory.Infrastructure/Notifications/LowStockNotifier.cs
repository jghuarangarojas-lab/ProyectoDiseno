using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using MsInventory.Application.Abstractions;
using MsInventory.Domain.Events;
using MsInventory.Infrastructure.Hubs;

namespace MsInventory.Infrastructure.Notifications;

/// <summary>
/// Publica alertas de stock y vencimiento en /hubs/inventory.
/// Implementa tanto la interfaz legacy como el nuevo IInventoryAlertNotifier.
/// </summary>
public sealed class LowStockNotifier : ILowStockNotifier, IInventoryAlertNotifier
{
    private readonly IHubContext<InventoryHub> _hubContext;
    private readonly ILogger<LowStockNotifier> _logger;

    public LowStockNotifier(IHubContext<InventoryHub> hubContext, ILogger<LowStockNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public Task NotifyAsync(LowStockDetectedEvent domainEvent, CancellationToken cancellationToken = default) =>
        NotifyLowStockAsync(domainEvent, cancellationToken);

    public async Task NotifyLowStockAsync(LowStockDetectedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var payload = new LowStockAlertPayload(
            domainEvent.ProductId,
            domainEvent.Sku,
            domainEvent.CommonName,
            domainEvent.Category,
            domainEvent.StockAvailable,
            domainEvent.StockMinimum,
            domainEvent.SuggestedOrderQuantity,
            domainEvent.DetectedAtUtc);

        await _hubContext.Clients.All.SendAsync(InventoryHubEvents.ReceiveLowStockAlert, payload, cancellationToken);

        // Compatibilidad con clientes ya desplegados que escuchan el evento anterior.
        await _hubContext.Clients.All.SendAsync(InventoryHubEvents.LowStockAlert, payload, cancellationToken);

        _logger.LogWarning(
            "ReceiveLowStockAlert emitido para {Sku} ({CommonName}): disponible {StockAvailable} < mínimo {StockMinimum}",
            payload.Sku,
            payload.CommonName,
            payload.StockAvailable,
            payload.StockMinimum);
    }

    public async Task NotifyExpirationAsync(ExpirationDetectedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var payload = new ExpirationAlertPayload(
            domainEvent.LoteId,
            domainEvent.CodigoLote,
            domainEvent.EspecieId,
            domainEvent.DiasRestantes,
            domainEvent.FechaVencimiento,
            domainEvent.NivelAlerta,
            domainEvent.DetectedAtUtc);

        await _hubContext.Clients.All.SendAsync(InventoryHubEvents.ReceiveExpirationAlert, payload, cancellationToken);

        _logger.LogWarning(
            "ReceiveExpirationAlert emitido para el lote {CodigoLote}: {NivelAlerta} ({DiasRestantes} días)",
            payload.CodigoLote,
            payload.NivelAlerta,
            payload.DiasRestantes);
    }
}
