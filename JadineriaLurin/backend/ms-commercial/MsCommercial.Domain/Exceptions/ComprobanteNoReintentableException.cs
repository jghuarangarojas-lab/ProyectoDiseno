namespace MsCommercial.Domain.Exceptions;

public sealed class ComprobanteNoReintentableException : CommercialDomainException
{
    public ComprobanteNoReintentableException(string estadoActual)
        : base($"Solo se pueden reenviar a SUNAT comprobantes en contingencia. Estado actual: {estadoActual}.")
    {
    }
}
