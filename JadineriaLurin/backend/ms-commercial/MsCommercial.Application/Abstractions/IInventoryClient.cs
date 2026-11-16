namespace MsCommercial.Application.Abstractions;

public sealed record InventoryProduct(
    Guid Id,
    string Sku,
    string Nombre,
    string Categoria,
    decimal StockDisponible,
    string? ImagenUrl);

/// <summary>Cliente tipado hacia ms-inventory (validación y descuento de stock).</summary>
public interface IInventoryClient
{
    Task<IReadOnlyList<InventoryProduct>> GetProductsAsync(CancellationToken cancellationToken = default);

    /// <summary>Descuenta stock y lanza <see cref="Exceptions.IntegrationException"/> si el servicio lo rechaza.</summary>
    Task DeductStockAsync(Guid productoId, int cantidad, string motivo, CancellationToken cancellationToken = default);
}
