namespace MsCommercial.Application.Exceptions;

/// <summary>Falla al comunicarse con otro microservicio (inventario, delivery).</summary>
public sealed class IntegrationException : Exception
{
    public IntegrationException(string message) : base(message)
    {
    }

    public IntegrationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
