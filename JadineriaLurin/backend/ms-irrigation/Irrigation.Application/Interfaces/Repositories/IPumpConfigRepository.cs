using Irrigation.Domain.Entities;

namespace Irrigation.Application.Interfaces.Repositories;

public interface IPumpConfigRepository
{
    Task<ConfiguracionBomba> GetOrCreateAsync(CancellationToken cancellationToken = default);
}
