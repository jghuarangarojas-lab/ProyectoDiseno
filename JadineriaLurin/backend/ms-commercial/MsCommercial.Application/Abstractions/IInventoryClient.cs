namespace MsCommercial.Application.Abstractions;

public sealed record InventoryProduct(
    Guid Id,
    string Sku,
    string Nombre,
    string Categoria,
    decimal StockDisponible,
    string? ImagenUrl);

/// <summary>Ítem enviado al descuento FEFO por lote de ms-inventory.</summary>
/// <param name="ProductoId">Id del producto/insumo.</param>
/// <param name="TipoItem">"Especie" (FEFO por lotes) o "Insumo" (stock simple).</param>
/// <param name="Cantidad">Cantidad agregada del producto en la venta.</param>
public sealed record InventoryStockItem(
    Guid ProductoId,
    string TipoItem,
    decimal Cantidad,
    string? CodigoLote = null);

/// <summary>Línea confirmada por ms-inventory, con xmin y lote FEFO aplicados.</summary>
public sealed record InventoryStockLineResult(
    Guid ProductoId,
    string TipoItem,
    decimal Cantidad,
    string? CodigoLote,
    string? ConcurrencyToken);

/// <summary>Cliente tipado hacia ms-inventory (validación y descuento de stock).</summary>
public interface IInventoryClient
{
    Task<IReadOnlyList<InventoryProduct>> GetProductsAsync(CancellationToken cancellationToken = default);

    /// <summary>Descuenta stock y lanza <see cref="Exceptions.IntegrationException"/> si el servicio lo rechaza.</summary>
    Task DeductStockAsync(Guid productoId, int cantidad, string motivo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Descuenta un lote completo de forma transaccional usando el endpoint FEFO
    /// existente <c>POST /api/inventory/stock/deduct</c> (contrato batch con
    /// <c>ventaId</c> e <c>items[]</c>). El token de concurrencia se envía como
    /// campo adicional: los despliegues que aún no lo soportan lo ignoran, pero
    /// permite al equipo de inventario exigir un UPDATE ... WHERE ... RETURNING
    /// sin cambiar este cliente.
    /// </summary>
    Task<IReadOnlyList<InventoryStockLineResult>> DeductStockBatchAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockItem> items,
        string? concurrencyToken = null,
        CancellationToken cancellationToken = default);

    /// <summary>Compensa un descuento previo mediante <c>POST /api/inventory/stock/release</c>.</summary>
    Task ReleaseStockAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockItem> items,
        CancellationToken cancellationToken = default);
}
