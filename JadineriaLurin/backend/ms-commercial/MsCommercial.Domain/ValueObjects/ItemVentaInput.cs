using MsCommercial.Domain.Enums;

namespace MsCommercial.Domain.ValueObjects;

/// <summary>Datos de entrada de una línea de venta antes de aplicar descuentos.</summary>
public sealed record ItemVentaInput(
    Guid ProductoId,
    string Sku,
    string ProductoNombre,
    TipoItem TipoItem,
    int Cantidad,
    decimal PrecioUnitario);
