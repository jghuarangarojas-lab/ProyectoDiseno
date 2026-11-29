using MsCommercial.Application.DTOs;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Application.Interfaces.Repositories;

public interface IVentaRepository
{
    Task AddAsync(Venta venta, CancellationToken cancellationToken = default);
    Task<Venta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca por <c>sale_code</c>, columna con índice único ya existente.</summary>
    Task<Venta?> GetByCodigoAsync(string codigoVenta, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Venta>> QueryAsync(VentaQuery query, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
