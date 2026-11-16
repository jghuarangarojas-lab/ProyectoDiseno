using MsCommercial.Domain.Entities;

namespace MsCommercial.Application.Interfaces.Repositories;

public interface ICajaTurnoRepository
{
    Task<CajaTurno?> GetOpenByCajeroAsync(Guid cajeroId, CancellationToken cancellationToken = default);
    Task<CajaTurno?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(CajaTurno caja, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
