using Irrigation.Domain.Entities;

namespace Irrigation.Application.Interfaces.Repositories;

public interface IPumpConfigRepository
{
    Task<ConfiguracionBomba> GetOrCreateAsync(CancellationToken cancellationToken = default);

    /// <summary>Bloquea la fila de la bomba (SELECT … FOR UPDATE) para reservar capacidad.</summary>
    Task<ConfiguracionBomba> GetLockedOrCreateAsync(CancellationToken cancellationToken = default);
}
