namespace MsCommercial.Domain.Exceptions;

public sealed class CajaYaAbiertaException : CommercialDomainException
{
    public CajaYaAbiertaException(Guid cajeroId, Guid cajaId)
        : base($"El cajero '{cajeroId}' ya tiene una caja abierta ({cajaId}). Ciérrela antes de abrir un nuevo turno.")
    {
    }
}
