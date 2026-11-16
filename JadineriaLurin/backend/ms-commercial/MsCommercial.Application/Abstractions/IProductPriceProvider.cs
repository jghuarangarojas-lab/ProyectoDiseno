using MsCommercial.Application.Common;

namespace MsCommercial.Application.Abstractions;

/// <summary>Resuelve el precio minorista/mayorista de un SKU del catálogo.</summary>
public interface IProductPriceProvider
{
    ProductPrice Get(string sku, string categoria);
}
