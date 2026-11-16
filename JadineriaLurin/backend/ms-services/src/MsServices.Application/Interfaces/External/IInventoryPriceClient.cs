namespace MsServices.Application.Interfaces.External;

/// <summary>
/// Consulta precios/catálogo en ms-inventory. Si el servicio no está disponible,
/// la implementación devuelve <c>null</c> y el dominio usa el precio local.
/// </summary>
public interface IInventoryPriceClient
{
    Task<decimal?> GetReferentialPriceAsync(Guid servicioCatalogoId, CancellationToken cancellationToken = default);
}
