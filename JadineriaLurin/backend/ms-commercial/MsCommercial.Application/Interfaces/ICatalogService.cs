using MsCommercial.Application.DTOs;

namespace MsCommercial.Application.Interfaces;

public interface ICatalogService
{
    Task<CatalogDto> GetCatalogAsync(string? search, string? category, CancellationToken cancellationToken = default);
}
