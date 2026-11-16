namespace MsCommercial.Application.Common;

/// <summary>Reglas de precio y descuento usadas por el POS y el dominio comercial.</summary>
public sealed class CommercialPricingOptions
{
    public const string SectionName = "Pricing";

    /// <summary>Cantidad mínima por línea para aplicar descuento mayorista.</summary>
    public int WholesaleMinimumQuantity { get; set; } = 10;

    /// <summary>Porcentaje de descuento mayorista por línea que supera el umbral.</summary>
    public decimal WholesaleDiscountPercent { get; set; } = 10m;

    /// <summary>Precios base por SKU. Si un SKU no está listado se usa el precio por defecto.</summary>
    public Dictionary<string, ProductPriceOptions> Products { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public decimal DefaultMinoristaPrice { get; set; } = 20m;

    public decimal DefaultMayoristaPrice { get; set; } = 16m;
}

public sealed class ProductPriceOptions
{
    public decimal Minorista { get; set; }
    public decimal Mayorista { get; set; }
}

public readonly record struct ProductPrice(decimal Minorista, decimal Mayorista);
