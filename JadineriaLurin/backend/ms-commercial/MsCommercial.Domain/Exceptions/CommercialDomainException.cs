namespace MsCommercial.Domain.Exceptions;

/// <summary>Error de regla de negocio del dominio comercial.</summary>
public class CommercialDomainException : Exception
{
    public CommercialDomainException(string message) : base(message)
    {
    }

    public CommercialDomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
