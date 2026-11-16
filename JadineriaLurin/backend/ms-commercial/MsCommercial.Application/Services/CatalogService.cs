using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Application.Services;

public sealed class CatalogService : ICatalogService
{
    private readonly IInventoryClient _inventoryClient;
    private readonly IProductPriceProvider _priceProvider;
    private readonly CommercialPricingOptions _pricing;

    public CatalogService(
        IInventoryClient inventoryClient,
        IProductPriceProvider priceProvider,
        IOptions<CommercialPricingOptions> pricing)
    {
        _inventoryClient = inventoryClient;
        _priceProvider = priceProvider;
        _pricing = pricing.Value;
    }

    public async Task<CatalogDto> GetCatalogAsync(
        string? search,
        string? category,
        CancellationToken cancellationToken = default)
    {
        var products = await _inventoryClient.GetProductsAsync(cancellationToken);

        var term = search?.Trim();
        var categoryFilter = category?.Trim();

        var items = products
            .Select(product =>
            {
                var derivedCategory = NormalizeCategory(product);
                var price = _priceProvider.Get(product.Sku, derivedCategory);

                return new CatalogProductDto(
                    product.Id,
                    product.Sku,
                    product.Nombre,
                    derivedCategory,
                    price.Minorista,
                    price.Mayorista,
                    product.StockDisponible,
                    product.ImagenUrl,
                    derivedCategory.Equals("Plantas", StringComparison.OrdinalIgnoreCase)
                        ? "PlantaLote"
                        : "Insumo");
            })
            .Where(item =>
                string.IsNullOrWhiteSpace(term)
                || item.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.Sku.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Where(item =>
                string.IsNullOrWhiteSpace(categoryFilter)
                || string.Equals(item.Categoria, categoryFilter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.Categoria)
            .ThenBy(item => item.Nombre)
            .ToList();

        return new CatalogDto(
            items,
            _pricing.WholesaleMinimumQuantity,
            _pricing.WholesaleDiscountPercent);
    }

    /// <summary>
    /// Homologa las categorías libres de inventario a las familias del POS:
    /// Plantas, Sustratos, Macetas, Fertilizantes (y conserva las demás).
    /// </summary>
    private static string NormalizeCategory(InventoryProduct product)
    {
        var category = product.Categoria?.Trim() ?? string.Empty;
        var name = product.Nombre.ToLowerInvariant();

        if (category.Equals("Plantas", StringComparison.OrdinalIgnoreCase))
            return "Plantas";

        if (name.Contains("sustrato") || name.Contains("tierra"))
            return "Sustratos";

        if (name.Contains("fertilizante") || name.Contains("abono"))
            return "Fertilizantes";

        if (category.Equals("Macetas", StringComparison.OrdinalIgnoreCase) || name.Contains("maceta"))
            return "Macetas";

        return category;
    }
}
