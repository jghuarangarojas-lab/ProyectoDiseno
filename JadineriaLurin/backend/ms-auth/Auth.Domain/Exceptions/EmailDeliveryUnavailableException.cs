namespace Auth.Domain.Exceptions;

/// <summary>
/// El token de recuperación no puede quedar activo si el correo no se pudo
/// entregar. El middleware de ms-auth traduce esta excepción a 503 con un
/// mensaje controlado, sin exponer detalles del SMTP ni stack trace.
/// </summary>
public sealed class EmailDeliveryUnavailableException : DomainException
{
    public const string DefaultMessage =
        "El servicio de correo no está disponible en este momento. Inténtalo nuevamente más tarde.";

    public EmailDeliveryUnavailableException()
        : base(DefaultMessage)
    {
    }

    public EmailDeliveryUnavailableException(Exception innerException)
        : base(DefaultMessage, innerException)
    {
    }
}
