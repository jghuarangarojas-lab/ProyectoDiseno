namespace MsServices.Domain.Exceptions;

/// <summary>Violación de una regla de negocio del dominio de servicios.</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>El recurso solicitado no existe en el contexto del módulo.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message)
    {
    }
}

/// <summary>Conflicto de negocio (por ejemplo, sobreagendamiento de un jardinero).</summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message) : base(message)
    {
    }
}
