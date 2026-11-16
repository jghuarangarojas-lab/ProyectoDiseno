namespace MsCommercial.Domain.Enums;

public enum MedioPago
{
    Efectivo = 1,
    TarjetaPOS = 2,
    BilleteraDigital = 3
}

public static class MedioPagoExtensions
{
    public static string ToCode(this MedioPago medioPago) => medioPago switch
    {
        MedioPago.Efectivo => "Efectivo",
        MedioPago.TarjetaPOS => "TarjetaPOS",
        MedioPago.BilleteraDigital => "BilleteraDigital",
        _ => throw new ArgumentOutOfRangeException(nameof(medioPago), medioPago, null)
    };

    public static MedioPago FromCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty).Replace(" ", string.Empty);
        return normalized switch
        {
            "" or "EFECTIVO" => MedioPago.Efectivo,
            "TARJETAPOS" or "TARJETA" or "POS" => MedioPago.TarjetaPOS,
            "BILLETERADIGITAL" or "YAPE" or "PLIN" => MedioPago.BilleteraDigital,
            _ => throw new Exceptions.CommercialDomainException(
                $"Medio de pago inválido: '{code}'. Valores permitidos: Efectivo, TarjetaPOS, BilleteraDigital.")
        };
    }
}
