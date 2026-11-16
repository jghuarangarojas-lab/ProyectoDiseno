using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.External;
using MsServices.Application.Interfaces.Services;
using MsServices.Domain.Abstractions;

namespace MsServices.Application.Services;

public sealed class ServicioCatalogoService : IServicioCatalogoService
{
    private readonly IServicioCatalogoRepository _catalogo;
    private readonly IInventoryPriceClient _inventoryPrices;

    public ServicioCatalogoService(
        IServicioCatalogoRepository catalogo,
        IInventoryPriceClient inventoryPrices)
    {
        _catalogo = catalogo;
        _inventoryPrices = inventoryPrices;
    }

    public async Task<IReadOnlyList<ServicioCatalogoDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var servicios = await _catalogo.ListAsync(onlyActive: true, cancellationToken);
        var result = new List<ServicioCatalogoDto>(servicios.Count);

        foreach (var servicio in servicios)
        {
            decimal? precioInventario = null;

            // Si el catálogo local no tiene precio, se consulta ms-inventory de forma tolerante a fallos.
            if (servicio.PrecioReferencial <= 0)
            {
                try
                {
                    precioInventario = await _inventoryPrices.GetReferentialPriceAsync(servicio.Id, cancellationToken);
                }
                catch
                {
                    precioInventario = null;
                }
            }

            result.Add(servicio.ToDto(precioInventario));
        }

        return result;
    }
}
