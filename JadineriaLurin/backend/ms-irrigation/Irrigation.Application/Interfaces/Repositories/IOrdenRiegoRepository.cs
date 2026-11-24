using Irrigation.Domain.Entities;

namespace Irrigation.Application.Interfaces.Repositories;

public interface IOrdenRiegoRepository
{
    Task<OrdenRiego?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrdenRiego?> GetLastActiveBySectorAsync(Guid sectorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrdenRiego>> ListPendingAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrdenRiego>> ListExecutingAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrdenRiego>> ListAsync(
        Guid? sectorId,
        string? origen,
        string? estado,
        int limit,
        CancellationToken cancellationToken = default);

    Task AddAsync(OrdenRiego orden, CancellationToken cancellationToken = default);
}
