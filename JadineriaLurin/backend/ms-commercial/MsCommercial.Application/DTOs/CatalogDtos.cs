namespace MsCommercial.Application.DTOs;

public sealed record CatalogProductDto(
    Guid ProductoId,
    string Sku,
    string Nombre,
    string Categoria,
    decimal PrecioMinorista,
    decimal PrecioMayorista,
    decimal StockDisponible,
    string? ImagenUrl,
    string TipoItem);

public sealed record CatalogDto(
    IReadOnlyList<CatalogProductDto> Items,
    decimal WholesaleMinimumQuantity,
    decimal WholesaleDiscountPercent);
