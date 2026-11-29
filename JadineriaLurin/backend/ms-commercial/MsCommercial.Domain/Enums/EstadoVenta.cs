namespace MsCommercial.Domain.Enums;

/// <summary>
/// Estado lógico de la venta. No se persiste en una columna nueva: el estado se
/// reconstruye desde el outbox JSON (ver ms-commercial Infrastructure/Storage).
/// </summary>
public enum EstadoVenta
{
    Confirmada = 1,
    PendienteReintentoDelivery = 2,
    Compensada = 3,
    Fallida = 4
}

public static class EstadoVentaExtensions
{
    public static string ToCode(this EstadoVenta estado) => estado switch
    {
        EstadoVenta.Confirmada => "Confirmada",
        EstadoVenta.PendienteReintentoDelivery => "PendienteReintentoDelivery",
        EstadoVenta.Compensada => "Compensada",
        EstadoVenta.Fallida => "Fallida",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, null)
    };

    public static EstadoVenta FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty);
        return normalized switch
        {
            "" or "CONFIRMADA" => EstadoVenta.Confirmada,
            "PENDIENTEREINTENTODELIVERY" or "PENDIENTE" => EstadoVenta.PendienteReintentoDelivery,
            "COMPENSADA" => EstadoVenta.Compensada,
            "FALLIDA" => EstadoVenta.Fallida,
            _ => throw new Exceptions.CommercialDomainException(
                $"Estado de venta inválido: '{code}'.")
        };
    }
}
