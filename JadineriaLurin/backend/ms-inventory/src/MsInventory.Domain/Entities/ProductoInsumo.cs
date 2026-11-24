using MsInventory.Domain.Enums;
using MsInventory.Domain.Events;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Domain.Entities;

/// <summary>Raíz de agregado de insumos. Publica un evento de stock crítico al cruzar el mínimo.</summary>
public class ProductoInsumo
{
    public Guid Id { get; set; }
    public Guid CategoriaId { get; set; }
    public string Sku { get; set; } = null!;
    public string Nombre { get; set; } = null!;
    public TipoInsumo TipoInsumo { get; set; }
    public decimal StockActual { get; set; }
    public decimal StockMinimo { get; set; }
    public decimal PrecioUnitario { get; set; }
    public string UnidadMedida { get; set; } = null!;
    public DateOnly? FechaVencimiento { get; set; }
    public string? ImagenUrl { get; set; }
    public bool Activo { get; set; } = true;

    public Categoria? Categoria { get; set; }

    /// <summary>Evento pendiente de publicar por la capa de aplicación tras el descuento.</summary>
    public LowStockDetectedEvent? LowStockEvent { get; private set; }

    public bool EstaBajoStockMinimo => StockActual <= StockMinimo;

    public static ProductoInsumo Crear(
        Guid categoriaId,
        string sku,
        string nombre,
        TipoInsumo tipoInsumo,
        decimal stockActual,
        decimal stockMinimo,
        decimal precioUnitario,
        string unidadMedida,
        DateOnly? fechaVencimiento = null,
        string? imagenUrl = null)
    {
        if (categoriaId == Guid.Empty)
            throw new DomainException("La categoría del insumo es obligatoria.");
        if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El SKU y el nombre del insumo son obligatorios.");
        if (string.IsNullOrWhiteSpace(unidadMedida))
            throw new DomainException("La unidad de medida es obligatoria.");
        if (stockActual < 0 || stockMinimo < 0 || precioUnitario < 0)
            throw new DomainException("Stock y precio no pueden ser negativos.");

        return new ProductoInsumo
        {
            Id = Guid.NewGuid(),
            CategoriaId = categoriaId,
            Sku = sku.Trim(),
            Nombre = nombre.Trim(),
            TipoInsumo = tipoInsumo,
            StockActual = stockActual,
            StockMinimo = stockMinimo,
            PrecioUnitario = precioUnitario,
            UnidadMedida = unidadMedida.Trim(),
            FechaVencimiento = fechaVencimiento,
            ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? null : imagenUrl.Trim(),
            Activo = true
        };
    }

    public void DescontarStock(decimal cantidad)
    {
        if (cantidad <= 0)
            throw new DomainException("La cantidad a descontar debe ser mayor a cero.");
        if (cantidad > StockActual)
            throw new DomainException(
                $"Stock insuficiente para '{Nombre}' ({Sku}): se solicitaron {cantidad} y hay {StockActual} {UnidadMedida}.");

        StockActual -= cantidad;

        if (EstaBajoStockMinimo)
        {
            LowStockEvent = new LowStockDetectedEvent(
                Id,
                Sku,
                Nombre,
                TipoInsumo.ToString(),
                StockActual,
                StockMinimo);
        }
    }

    public void Restock(decimal cantidadIngreso, DateOnly? nuevaFechaVencimiento = null)
    {
        if (cantidadIngreso <= 0)
            throw new DomainException("La cantidad de ingreso debe ser mayor a cero.");

        StockActual += cantidadIngreso;
        if (nuevaFechaVencimiento.HasValue)
            FechaVencimiento = nuevaFechaVencimiento.Value;

        if (!EstaBajoStockMinimo)
            LowStockEvent = null;
    }

    public LowStockDetectedEvent? ConsumirLowStockEvent()
    {
        var pending = LowStockEvent;
        LowStockEvent = null;
        return pending;
    }
}
