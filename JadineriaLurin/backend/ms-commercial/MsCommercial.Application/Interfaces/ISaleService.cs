using MsCommercial.Application.DTOs;

namespace MsCommercial.Application.Interfaces;

public interface ISaleService
{
    Task<VentaDetailDto> CreateAsync(Guid cajeroId, CreateVentaPosDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VentaSummaryDto>> QueryAsync(VentaQuery query, CancellationToken cancellationToken = default);
    Task<VentaDetailDto> GetAsync(Guid ventaId, CancellationToken cancellationToken = default);
}
