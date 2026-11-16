namespace MsCommercial.Domain.Enums;

public enum ClienteTipoDoc
{
    DNI = 1,
    RUC = 2,
    SinDocumento = 3
}

public static class ClienteTipoDocExtensions
{
    public static string ToCode(this ClienteTipoDoc tipo) => tipo switch
    {
        ClienteTipoDoc.DNI => "DNI",
        ClienteTipoDoc.RUC => "RUC",
        ClienteTipoDoc.SinDocumento => "SinDocumento",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    /// <summary>Código de catálogo SUNAT (01 = DNI, 06 = RUC, 0 = sin documento).</summary>
    public static string ToSunatCode(this ClienteTipoDoc tipo) => tipo switch
    {
        ClienteTipoDoc.DNI => "1",
        ClienteTipoDoc.RUC => "6",
        ClienteTipoDoc.SinDocumento => "0",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, null)
    };

    public static ClienteTipoDoc FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
        return normalized switch
        {
            "" or "SINDOCUMENTO" or "SIN_DOCUMENTO" or "SIN DOCUMENTO" => ClienteTipoDoc.SinDocumento,
            "DNI" => ClienteTipoDoc.DNI,
            "RUC" => ClienteTipoDoc.RUC,
            _ => throw new Exceptions.CommercialDomainException(
                $"Tipo de documento de cliente inválido: '{code}'. Valores permitidos: DNI, RUC, SinDocumento.")
        };
    }
}
