using Irrigation.Domain.Entities;

namespace Irrigation.Application.Interfaces.Repositories;

public interface ISectorRiegoRepository
{
    Task<IReadOnlyList<SectorRiego>> ListAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SectorRiego>> ListActiveAsync(CancellationToken cancellationToken = default);

    Task<SectorRiego?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SectorRiego?> GetByCodigoAsync(string codigoSector, CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    Task AddAsync(SectorRiego sector, CancellationToken cancellationToken = default);
}
