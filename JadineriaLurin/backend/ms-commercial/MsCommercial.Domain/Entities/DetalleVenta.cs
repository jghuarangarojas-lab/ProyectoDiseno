using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Domain.Entities;

public class DetalleVenta
{
    public Guid Id { get; private set; }
    public Guid VentaId { get; private set; }
    public Guid ProductoId { get; private set; }
    public string Sku { get; private set; } = null!;
    public string ProductoNombre { get; private set; } = null!;
    public TipoItem TipoItem { get; private set; }
    public int Cantidad { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public decimal DescuentoItem { get; private set; }
    public decimal SubtotalItem { get; private set; }

    private DetalleVenta()
    {
    }

    internal DetalleVenta(
        Guid ventaId,
        Guid productoId,
        string sku,
        string productoNombre,
        TipoItem tipoItem,
        int cantidad,
        decimal precioUnitario,
        decimal descuentoItem)
    {
        if (productoId == Guid.Empty)
            throw new CommercialDomainException("Cada línea debe indicar el producto de inventario.");

        if (string.IsNullOrWhiteSpace(sku))
            throw new CommercialDomainException("Cada línea debe indicar el SKU del producto.");

        if (string.IsNullOrWhiteSpace(productoNombre))
            throw new CommercialDomainException("Cada línea debe indicar el nombre del producto.");

        if (cantidad <= 0)
            throw new CommercialDomainException($"La cantidad de '{sku}' debe ser mayor a cero.");

        if (precioUnitario <= 0m)
            throw new CommercialDomainException($"El precio unitario de '{sku}' debe ser mayor a cero.");

        var bruto = Math.Round(precioUnitario * cantidad, 2, MidpointRounding.AwayFromZero);
        var descuento = Math.Round(descuentoItem, 2, MidpointRounding.AwayFromZero);

        if (descuento < 0m || descuento > bruto)
            throw new CommercialDomainException($"El descuento de '{sku}' está fuera de rango.");

        Id = Guid.NewGuid();
        VentaId = ventaId;
        ProductoId = productoId;
        Sku = sku.Trim();
        ProductoNombre = productoNombre.Trim();
        TipoItem = tipoItem;
        Cantidad = cantidad;
        PrecioUnitario = Math.Round(precioUnitario, 2, MidpointRounding.AwayFromZero);
        DescuentoItem = descuento;
        SubtotalItem = bruto - descuento;
    }
}
