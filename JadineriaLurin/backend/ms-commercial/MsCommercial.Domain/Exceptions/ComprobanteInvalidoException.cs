namespace MsCommercial.Domain.Exceptions;

public sealed class ComprobanteInvalidoException : CommercialDomainException
{
    public ComprobanteInvalidoException(string message) : base(message)
    {
    }
}
