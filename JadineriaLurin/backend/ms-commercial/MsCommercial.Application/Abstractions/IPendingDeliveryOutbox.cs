using MsCommercial.Domain.Enums;

namespace MsCommercial.Application.Abstractions;

/// <summary>
/// Registro del outbox de entrega pendiente. Guarda los datos necesarios para
/// reintentar la orden sin volver a pedirlos al POS.
/// </summary>
public sealed class PendingDeliveryRecord
{
    public Guid VentaId { get; set; }
    public string? IdempotencyKey { get; set; }
    /// <summary>
    /// Hash SHA-256 del payload canónico. Sirve como recibo de la clave: permite
    /// rechazar un reintento con el mismo Idempotency-Key pero otro body sin
    /// crear columnas ni tablas nuevas.
    /// </summary>
    public string? PayloadHash { get; set; }
    public EstadoVenta EstadoVenta { get; set; } = EstadoVenta.PendienteReintentoDelivery;
    public DeliveryFromSaleRequest? DeliveryRequest { get; set; }
    public string? DeliveryError { get; set; }
    public Guid? DeliveryOrderId { get; set; }
    public int Attempts { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Outbox de entrega pendiente. Se implementa como archivo JSON porque la
/// restricción del módulo prohíbe crear columnas o tablas nuevas: el volumen
/// <c>commercial_storage</c> ya está montado para los PDF y sirve de almacén.
/// </summary>
public interface IPendingDeliveryOutbox
{
    Task SaveAsync(PendingDeliveryRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingDeliveryRecord>> ListAsync(CancellationToken cancellationToken = default);
    Task<PendingDeliveryRecord?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default);
    Task<PendingDeliveryRecord?> GetByIdempotencyKeyAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid ventaId, CancellationToken cancellationToken = default);
}
