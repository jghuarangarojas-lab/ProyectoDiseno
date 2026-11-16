namespace MsCommercial.Domain.Enums;

public enum EstadoSunat
{
    Borrador = 1,
    EnviadoSunat = 2,
    Aceptado = 3,
    Rechazado = 4,
    EnContingencia = 5
}

public static class EstadoSunatExtensions
{
    public static string ToCode(this EstadoSunat estado) => estado switch
    {
        EstadoSunat.Borrador => "Borrador",
        EstadoSunat.EnviadoSunat => "EnviadoSunat",
        EstadoSunat.Aceptado => "Aceptado",
        EstadoSunat.Rechazado => "Rechazado",
        EstadoSunat.EnContingencia => "EnContingencia",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, null)
    };

    public static EstadoSunat FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty);
        return normalized switch
        {
            "" or "BORRADOR" => EstadoSunat.Borrador,
            "ENVIADOSUNAT" or "ENVIADO" => EstadoSunat.EnviadoSunat,
            "ACEPTADO" => EstadoSunat.Aceptado,
            "RECHAZADO" => EstadoSunat.Rechazado,
            "ENCONTINGENCIA" or "CONTINGENCIA" => EstadoSunat.EnContingencia,
            _ => throw new Exceptions.CommercialDomainException(
                $"Estado SUNAT inválido: '{code}'. Valores permitidos: Borrador, EnviadoSunat, Aceptado, Rechazado, EnContingencia.")
        };
    }
}
