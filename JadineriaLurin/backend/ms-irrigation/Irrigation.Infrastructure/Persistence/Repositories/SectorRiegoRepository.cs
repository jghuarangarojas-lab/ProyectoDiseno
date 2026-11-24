using Irrigation.Application.Interfaces.Repositories;
using Irrigation.Domain.Entities;
using Irrigation.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Irrigation.Infrastructure.Persistence.Repositories;

public sealed class SectorRiegoRepository : ISectorRiegoRepository
{
    private static readonly EstadoSectorRiego[] EstadosActivos =
    [
        EstadoSectorRiego.EsperandoAckApertura,
        EstadoSectorRiego.Regando,
        EstadoSectorRiego.EsperandoAckCierre
    ];

    private readonly IrrigationDbContext _dbContext;

    public SectorRiegoRepository(IrrigationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SectorRiego>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SectoresRiego
            .OrderBy(entity => entity.CodigoSector)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SectorRiego>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SectoresRiego
            .Where(entity => EstadosActivos.Contains(entity.Estado))
            .ToListAsync(cancellationToken);
    }

    public Task<SectorRiego?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.SectoresRiego.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);
    }

    public Task<SectorRiego?> GetByCodigoAsync(string codigoSector, CancellationToken cancellationToken = default)
    {
        var codigo = codigoSector.Trim().ToUpperInvariant();
        return _dbContext.SectoresRiego.FirstOrDefaultAsync(
            entity => entity.CodigoSector == codigo,
            cancellationToken);
    }

    public Task<int> CountActiveAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SectoresRiego.CountAsync(
            entity => EstadosActivos.Contains(entity.Estado),
            cancellationToken);
    }

    public async Task AddAsync(SectorRiego sector, CancellationToken cancellationToken = default)
    {
        await _dbContext.SectoresRiego.AddAsync(sector, cancellationToken);
    }
}
