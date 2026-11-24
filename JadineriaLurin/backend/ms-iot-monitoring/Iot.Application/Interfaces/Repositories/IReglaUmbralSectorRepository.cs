using Iot.Domain.Entities;

namespace Iot.Application.Interfaces.Repositories;

public interface IReglaUmbralSectorRepository
{
    Task<ReglaUmbralSector?> GetBySectorIdAsync(Guid sectorId, CancellationToken cancellationToken = default);

    Task<ReglaUmbralSector?> GetByCodigoSectorAsync(string codigoSector, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReglaUmbralSector>> GetAllAsync(CancellationToken cancellationToken = default);

    Task AddAsync(ReglaUmbralSector rule, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
