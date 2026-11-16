namespace MsCommercial.Domain.Exceptions;

public sealed class CajaNoAbiertaException : CommercialDomainException
{
    public CajaNoAbiertaException(Guid cajeroId)
        : base($"El cajero '{cajeroId}' no tiene una caja en estado ABIERTA. Debe abrir un turno antes de vender.")
    {
    }
}
