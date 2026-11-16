namespace MsCommercial.Domain.ValueObjects;

/// <summary>
/// Política de descuento automático por volumen para ventas mayoristas.
/// Si la cantidad de una línea alcanza el umbral, se aplica el porcentaje.
/// </summary>
public readonly record struct DescuentoMayorista(int CantidadMinima, decimal Porcentaje)
{
    public static DescuentoMayorista SinDescuento => new(int.MaxValue, 0m);

    public decimal Calcular(decimal precioUnitario, int cantidad)
    {
        if (cantidad < CantidadMinima || Porcentaje <= 0m)
            return 0m;

        return Math.Round(precioUnitario * cantidad * (Porcentaje / 100m), 2, MidpointRounding.AwayFromZero);
    }

    public void Validar()
    {
        if (CantidadMinima <= 0)
            throw new Exceptions.CommercialDomainException("La cantidad mínima para descuento mayorista debe ser mayor a cero.");

        if (Porcentaje is < 0m or > 100m)
            throw new Exceptions.CommercialDomainException("El porcentaje de descuento mayorista debe estar entre 0 y 100.");
    }
}
