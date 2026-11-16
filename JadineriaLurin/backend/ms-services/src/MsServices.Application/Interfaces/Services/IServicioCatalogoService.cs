using MsServices.Application.DTOs;

namespace MsServices.Application.Interfaces.Services;

public interface IServicioCatalogoService
{
    Task<IReadOnlyList<ServicioCatalogoDto>> ListAsync(CancellationToken cancellationToken = default);
}
