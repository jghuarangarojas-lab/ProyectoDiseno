namespace MsCommercial.Domain.Enums;

public enum TipoComprobante
{
    Boleta = 1,
    Factura = 2
}

public static class TipoComprobanteExtensions
{
    public const string SerieBoleta = "B001";
    public const string SerieFactura = "F001";

    public static string ToCode(this TipoComprobante tipo) => tipo switch
    {
        TipoComprobante.Boleta => "Boleta",
        TipoComprobante.Factura => "Factura",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    /// <summary>Código SUNAT: 03 = boleta, 01 = factura.</summary>
    public static string ToSunatCode(this TipoComprobante tipo) => tipo switch
    {
        TipoComprobante.Boleta => "03",
        TipoComprobante.Factura => "01",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    public static string SerieFor(this TipoComprobante tipo) => tipo switch
    {
        TipoComprobante.Boleta => SerieBoleta,
        TipoComprobante.Factura => SerieFactura,
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    public static TipoComprobante FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
        return normalized switch
        {
            "" or "BOLETA" or "B001" => TipoComprobante.Boleta,
            "FACTURA" or "F001" => TipoComprobante.Factura,
            _ => throw new Exceptions.CommercialDomainException(
                $"Tipo de comprobante inválido: '{code}'. Valores permitidos: Boleta, Factura.")
        };
    }
}
