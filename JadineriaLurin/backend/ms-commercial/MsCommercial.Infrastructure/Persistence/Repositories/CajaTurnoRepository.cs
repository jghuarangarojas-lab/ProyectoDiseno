using Microsoft.EntityFrameworkCore;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Persistence.Repositories;

public sealed class CajaTurnoRepository : ICajaTurnoRepository
{
    private readonly CommercialDbContext _dbContext;

    public CajaTurnoRepository(CommercialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<CajaTurno?> GetOpenByCajeroAsync(Guid cajeroId, CancellationToken cancellationToken = default) =>
        _dbContext.CajaTurnos.FirstOrDefaultAsync(
            caja => caja.CajeroId == cajeroId && caja.Estado == EstadoCaja.Abierta,
            cancellationToken);

    public Task<CajaTurno?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.CajaTurnos.FirstOrDefaultAsync(caja => caja.Id == id, cancellationToken);

    public async Task AddAsync(CajaTurno caja, CancellationToken cancellationToken = default) =>
        await _dbContext.CajaTurnos.AddAsync(caja, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
