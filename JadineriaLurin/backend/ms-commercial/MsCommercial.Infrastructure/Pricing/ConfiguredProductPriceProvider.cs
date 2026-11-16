using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;

namespace MsCommercial.Infrastructure.Pricing;

/// <summary>
/// Resuelve precios desde la sección <c>Pricing</c> de appsettings. Inventario no
/// administra precios, por lo que el catálogo comercial es la fuente de verdad.
/// </summary>
public sealed class ConfiguredProductPriceProvider : IProductPriceProvider
{
    private readonly CommercialPricingOptions _options;
    private readonly Dictionary<string, ProductPriceOptions> _products;

    public ConfiguredProductPriceProvider(IOptions<CommercialPricingOptions> options)
    {
        _options = options.Value;
        _products = new Dictionary<string, ProductPriceOptions>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in _options.Products)
            _products[entry.Key.Trim()] = entry.Value;
    }

    public ProductPrice Get(string sku, string categoria)
    {
        if (!string.IsNullOrWhiteSpace(sku) && _products.TryGetValue(sku.Trim(), out var configured))
        {
            var minorista = configured.Minorista > 0m ? configured.Minorista : _options.DefaultMinoristaPrice;
            var mayorista = configured.Mayorista > 0m ? configured.Mayorista : minorista;
            return new ProductPrice(minorista, mayorista);
        }

        var defaultMinorista = _options.DefaultMinoristaPrice > 0m ? _options.DefaultMinoristaPrice : 20m;
        var defaultMayorista = _options.DefaultMayoristaPrice > 0m ? _options.DefaultMayoristaPrice : defaultMinorista;

        return new ProductPrice(defaultMinorista, defaultMayorista);
    }
}
