using Iot.Application.Interfaces.Repositories;
using Iot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Iot.Infrastructure.Persistence.Repositories;

public sealed class ReglaUmbralSectorRepository : IReglaUmbralSectorRepository
{
    private readonly IotDbContext _dbContext;

    public ReglaUmbralSectorRepository(IotDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ReglaUmbralSector?> GetBySectorIdAsync(
        Guid sectorId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ReglasUmbralSector
            .FirstOrDefaultAsync(rule => rule.SectorId == sectorId, cancellationToken);
    }

    public Task<ReglaUmbralSector?> GetByCodigoSectorAsync(
        string codigoSector,
        CancellationToken cancellationToken = default)
    {
        var codigo = codigoSector.Trim();
        return _dbContext.ReglasUmbralSector
            .FirstOrDefaultAsync(rule => rule.CodigoSector == codigo, cancellationToken);
    }

    public async Task<IReadOnlyList<ReglaUmbralSector>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ReglasUmbralSector
            .OrderBy(rule => rule.CodigoSector)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(ReglaUmbralSector rule, CancellationToken cancellationToken = default)
    {
        _dbContext.ReglasUmbralSector.Add(rule);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
