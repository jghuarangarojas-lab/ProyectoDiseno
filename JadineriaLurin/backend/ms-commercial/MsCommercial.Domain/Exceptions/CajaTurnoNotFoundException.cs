namespace MsCommercial.Domain.Exceptions;

public sealed class CajaTurnoNotFoundException : CommercialDomainException
{
    public CajaTurnoNotFoundException(Guid cajaId)
        : base($"No existe un turno de caja con id '{cajaId}'.")
    {
    }
}
