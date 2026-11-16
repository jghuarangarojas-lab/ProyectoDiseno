using MsCommercial.Domain.Entities;

namespace MsCommercial.Application.Interfaces.Repositories;

public interface IComprobanteRepository
{
    Task AddAsync(Comprobante comprobante, CancellationToken cancellationToken = default);
    Task<Comprobante?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Incrementa y devuelve el correlativo de la serie de forma atómica.</summary>
    Task<int> GetNextCorrelativoAsync(string serie, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
