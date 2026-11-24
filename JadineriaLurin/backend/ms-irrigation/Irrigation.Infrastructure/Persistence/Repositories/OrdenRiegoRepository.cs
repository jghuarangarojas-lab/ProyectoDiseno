using Irrigation.Application.Interfaces.Repositories;
using Irrigation.Domain.Entities;
using Irrigation.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Irrigation.Infrastructure.Persistence.Repositories;

public sealed class OrdenRiegoRepository : IOrdenRiegoRepository
{
    private readonly IrrigationDbContext _dbContext;

    public OrdenRiegoRepository(IrrigationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<OrdenRiego?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.OrdenesRiego.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);
    }

    public Task<OrdenRiego?> GetLastActiveBySectorAsync(Guid sectorId, CancellationToken cancellationToken = default)
    {
        return _dbContext.OrdenesRiego
            .Where(entity => entity.SectorId == sectorId
                && (entity.EstadoOrden == EstadoOrdenRiego.PendienteAck
                    || entity.EstadoOrden == EstadoOrdenRiego.EnEjecucion))
            .OrderByDescending(entity => entity.FechaSolicitud)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrdenRiego>> ListPendingAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.OrdenesRiego
            .Where(entity => entity.EstadoOrden == EstadoOrdenRiego.PendienteAck)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrdenRiego>> ListExecutingAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.OrdenesRiego
            .Where(entity => entity.EstadoOrden == EstadoOrdenRiego.EnEjecucion)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrdenRiego>> ListAsync(
        Guid? sectorId,
        string? origen,
        string? estado,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.OrdenesRiego.AsQueryable();

        if (sectorId.HasValue && sectorId.Value != Guid.Empty)
        {
            query = query.Where(entity => entity.SectorId == sectorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(origen) && Enum.TryParse<OrigenOrden>(origen.Trim(), true, out var origenEnum))
        {
            query = query.Where(entity => entity.Origen == origenEnum);
        }

        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<EstadoOrdenRiego>(estado.Trim(), true, out var estadoEnum))
        {
            query = query.Where(entity => entity.EstadoOrden == estadoEnum);
        }

        return await query
            .OrderByDescending(entity => entity.FechaSolicitud)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(OrdenRiego orden, CancellationToken cancellationToken = default)
    {
        await _dbContext.OrdenesRiego.AddAsync(orden, cancellationToken);
    }
}
