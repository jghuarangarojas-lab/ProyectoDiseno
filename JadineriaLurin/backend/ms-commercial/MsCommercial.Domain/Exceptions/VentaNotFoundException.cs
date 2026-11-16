namespace MsCommercial.Domain.Exceptions;

public sealed class VentaNotFoundException : CommercialDomainException
{
    public VentaNotFoundException(Guid ventaId)
        : base($"No existe una venta con id '{ventaId}'.")
    {
    }
}
