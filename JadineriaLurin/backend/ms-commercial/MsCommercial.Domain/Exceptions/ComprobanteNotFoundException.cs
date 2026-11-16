namespace MsCommercial.Domain.Exceptions;

public sealed class ComprobanteNotFoundException : CommercialDomainException
{
    public ComprobanteNotFoundException(Guid comprobanteId)
        : base($"No existe un comprobante con id '{comprobanteId}'.")
    {
    }
}
