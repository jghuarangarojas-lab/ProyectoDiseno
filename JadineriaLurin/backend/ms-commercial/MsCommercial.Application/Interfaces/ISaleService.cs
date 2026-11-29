using MsCommercial.Application.DTOs;

namespace MsCommercial.Application.Interfaces;

public interface ISaleService
{
    /// <summary>
    /// Crea una venta. Si se envía <paramref name="idempotencyKey"/>, una segunda
    /// llamada con la misma clave devuelve el mismo comprobante sin volver a
    /// descontar stock ni a consumir correlativo.
    /// </summary>
    Task<VentaDetailDto> CreateAsync(
        Guid cajeroId,
        CreateVentaPosDto request,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VentaSummaryDto>> QueryAsync(VentaQuery query, CancellationToken cancellationToken = default);
    Task<VentaDetailDto> GetAsync(Guid ventaId, CancellationToken cancellationToken = default);

    /// <summary>Reintenta (de forma idempotente) la orden de entrega pendiente.</summary>
    Task<VentaDetailDto> RetryPendingDeliveryAsync(Guid ventaId, CancellationToken cancellationToken = default);

    /// <summary>Lista las ventas con entrega pendiente almacenadas en el outbox.</summary>
    Task<IReadOnlyList<PendingDeliveryDto>> GetPendingDeliveriesAsync(CancellationToken cancellationToken = default);
}
