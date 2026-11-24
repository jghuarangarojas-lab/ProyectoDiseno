using MsInventory.Application.DTOs;

namespace MsInventory.Application.Interfaces;

/// <summary>Casos de uso del catálogo físico, lotes, mermas, insumos y stock POS.</summary>
public interface IInventoryManagementService
{
    Task<IReadOnlyList<CatalogItemDto>> GetCatalogAsync(string? search, Guid? categoriaId, string? tipo, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoriaDto>> GetCategoriasAsync(CancellationToken cancellationToken = default);
    Task<CategoriaDto> CreateCategoriaAsync(CreateCategoriaDto request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EspecieVegetalDto>> GetEspeciesAsync(string? search, Guid? categoriaId, CancellationToken cancellationToken = default);
    Task<EspecieVegetalDto> CreateEspecieAsync(CreateEspecieVegetalDto request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LoteCultivoDto>> GetLotesAsync(Guid? especieId, string? estado, string? sector, int? proximosAVencerDias, CancellationToken cancellationToken = default);
    Task<LoteCultivoDto> CreateLoteAsync(CreateLoteCultivoDto request, CancellationToken cancellationToken = default);
    Task<LoteCultivoDto> UpdateLoteStatusLocationAsync(Guid id, UpdateLoteDto request, CancellationToken cancellationToken = default);

    Task<RegistroMermaDto> CreateRegistroMermaAsync(CreateRegistroMermaCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegistroMermaDto>> GetRegistrosMermaAsync(Guid? loteId, string? causa, DateTime? fechaInicio, DateTime? fechaFin, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductoInsumoDto>> GetProductosInsumoAsync(string? tipoInsumo, bool soloBajoStock, CancellationToken cancellationToken = default);
    Task<ProductoInsumoDto> CreateProductoInsumoAsync(CreateProductoInsumoDto request, CancellationToken cancellationToken = default);
    Task<ProductoInsumoDto> RestockProductoInsumoAsync(Guid id, RestockInsumoDto request, CancellationToken cancellationToken = default);

    Task<StockBatchResultDto> DeductStockBatchAsync(DeductStockBatchDto request, CancellationToken cancellationToken = default);
    Task<StockBatchResultDto> ReleaseStockBatchAsync(ReleaseStockBatchDto request, CancellationToken cancellationToken = default);
    Task<InventoryDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}
