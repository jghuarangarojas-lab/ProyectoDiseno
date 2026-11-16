namespace MsCommercial.Domain.Enums;

public enum TipoVenta
{
    Minorista = 1,
    Mayorista = 2
}

public static class TipoVentaExtensions
{
    public static string ToCode(this TipoVenta tipo) => tipo switch
    {
        TipoVenta.Minorista => "Minorista",
        TipoVenta.Mayorista => "Mayorista",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    public static TipoVenta FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
        return normalized switch
        {
            "" or "MINORISTA" => TipoVenta.Minorista,
            "MAYORISTA" => TipoVenta.Mayorista,
            _ => throw new Exceptions.CommercialDomainException(
                $"Tipo de venta inválido: '{code}'. Valores permitidos: Minorista, Mayorista.")
        };
    }
}
