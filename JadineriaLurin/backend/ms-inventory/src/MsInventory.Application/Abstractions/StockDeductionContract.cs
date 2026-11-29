using MsInventory.Domain.Enums;
using MsInventory.Domain.Events;

namespace MsInventory.Application.Abstractions;

/// <summary>
/// Operación de descuento atómico. El token es opcional y corresponde al valor
/// de <c>xmin::text</c> devuelto por la última actualización del producto.
/// </summary>
public sealed record StockDeductionCommand(
    Guid ProductId,
    decimal Quantity,
    string? Reason,
    string? ConcurrencyToken);

/// <summary>Lote elegible para FEFO (ya filtrado por estado y vencimiento).</summary>
public sealed record StockDeductionLot(
    Guid Id,
    int CantidadActual,
    DateOnly FechaVencimiento,
    string Estado);

/// <summary>Resultado de la actualización condicional sobre el producto.</summary>
public sealed record StockDeductionResult(
    Guid ProductId,
    string Sku,
    string CommonName,
    string Category,
    decimal StockAvailable,
    decimal StockMinimum,
    string ConcurrencyToken);

/// <summary>Item del lote que descuenta el POS (ruta batch/FEFO).</summary>
public sealed record StockBatchDeductionItem(
    Guid ProductoId,
    TipoItemStock TipoItem,
    decimal Cantidad);

/// <summary>
/// Descuento batch usado por el POS. El token de concurrencia es opcional y
/// corresponde a <c>xmin::text</c> del primer lote/insumo afectado.
/// </summary>
public sealed record StockBatchDeductionCommand(
    Guid VentaId,
    IReadOnlyList<StockBatchDeductionItem> Items,
    string? ConcurrencyToken);

/// <summary>Resultado de una línea del lote, con su token de concurrencia.</summary>
public sealed record StockBatchDeductionLine(
    Guid ProductoId,
    string TipoItem,
    decimal Cantidad,
    string Estado,
    string? CodigoLote,
    decimal StockRestante,
    string? ConcurrencyToken);

/// <summary>Resultado atómico del descuento batch y alertas generadas.</summary>
public sealed record StockBatchDeductionResult(
    IReadOnlyList<StockBatchDeductionLine> Items,
    IReadOnlyList<LowStockDetectedEvent> Alertas);

/// <summary>
/// Persistencia del descuento legacy y del lote POS. La implementación aplica
/// actualizaciones condicionales por fila dentro de una transacción; no expone
/// DbContext al servicio de aplicación ni requiere columnas nuevas (usa xmin).
/// </summary>
public interface IStockDeductionStore
{
    Task<StockDeductionResult> DeductAsync(
        StockDeductionCommand command,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Descuenta un lote completo con bloqueo pesimista de lotes y actualizaciones
    /// condicionales FEFO. Si cualquier fila ya no cumple la condición, revierte
    /// toda la transacción para evitar sobreventa con dos cajeros concurrentes.
    /// </summary>
    Task<StockBatchDeductionResult> DeductBatchAsync(
        StockBatchDeductionCommand command,
        CancellationToken cancellationToken = default);
}
