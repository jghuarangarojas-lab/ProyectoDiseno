using MsInventory.Domain.Entities;
using MsInventory.Domain.Enums;

namespace MsInventory.Domain.Abstractions;

/// <summary>
/// Repositorio del nuevo modelo físico: catálogo, lotes, mermas e insumos.
/// Se añade junto al repositorio legacy sin sustituirlo (migración incremental).
/// </summary>
public interface IInventoryCatalogRepository
{
    Task<IReadOnlyList<Categoria>> GetCategoriasAsync(bool soloActivas = true, CancellationToken cancellationToken = default);
    Task<Categoria?> GetCategoriaByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddCategoriaAsync(Categoria categoria, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EspecieVegetal>> GetEspeciesAsync(string? search, Guid? categoriaId, bool soloActivas = true, CancellationToken cancellationToken = default);
    Task<EspecieVegetal?> GetEspecieByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>
    /// Resuelve la especie asociada a un producto del catálogo legacy por SKU.
    /// El POS conoce el id de product_plants; los lotes viven por especie_id.
    /// </summary>
    Task<Guid?> GetEspecieIdByProductIdAsync(Guid productoId, CancellationToken cancellationToken = default);
    Task AddEspecieAsync(EspecieVegetal especie, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LoteCultivo>> GetLotesAsync(
        Guid? especieId,
        EstadoLote? estado,
        string? sector,
        int? proximosAVencerDias,
        CancellationToken cancellationToken = default);
    Task<LoteCultivo?> GetLoteByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoteCultivo>> GetLotesDisponiblesParaEspecieAsync(Guid especieId, CancellationToken cancellationToken = default);
    /// <summary>Busca un lote por código sin filtrar por estado (permite compensar lotes Agotado).</summary>
    Task<LoteCultivo?> GetLoteByCodigoParaReintegroAsync(string codigoLote, Guid especieId, CancellationToken cancellationToken = default);
    Task AddLoteAsync(LoteCultivo lote, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegistroMerma>> GetRegistrosMermaAsync(
        Guid? loteId,
        CausaMerma? causa,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        CancellationToken cancellationToken = default);
    Task AddRegistroMermaAsync(RegistroMerma registro, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductoInsumo>> GetProductosInsumoAsync(
        TipoInsumo? tipoInsumo,
        bool soloBajoStock,
        CancellationToken cancellationToken = default);
    Task<ProductoInsumo?> GetProductoInsumoByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductoInsumo>> GetProductosInsumoByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task AddProductoInsumoAsync(ProductoInsumo producto, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
