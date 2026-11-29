using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Application.Exceptions;

/// <summary>
/// La misma clave de idempotencia se reutilizó con otro payload, o el primer
/// intento ya fue compensado. Responder 409 evita reenviar un comprobante a SUNAT.
/// </summary>
public sealed class IdempotencyConflictException : CommercialDomainException
{
    public IdempotencyConflictException(string message) : base(message)
    {
    }
}
