using Microsoft.EntityFrameworkCore;
using MsInventory.Domain.Abstractions;
using MsInventory.Domain.Entities;
using MsInventory.Domain.Enums;
using MsInventory.Infrastructure.Persistence;

namespace MsInventory.Infrastructure.Persistence.Repositories;

/// <summary>Repositorio EF del catálogo físico (entidades añadidas en UpdateInventorySchema).</summary>
public sealed class InventoryCatalogRepository : IInventoryCatalogRepository
{
    private readonly InventoryDbContext _db;

    public InventoryCatalogRepository(InventoryDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Categoria>> GetCategoriasAsync(bool soloActivas = true, CancellationToken cancellationToken = default) =>
        await _db.Categorias
            .AsNoTracking()
            .Where(c => !soloActivas || c.Activo)
            .OrderBy(c => c.Nombre)
            .ToListAsync(cancellationToken);

    public Task<Categoria?> GetCategoriaByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Categorias.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task AddCategoriaAsync(Categoria categoria, CancellationToken cancellationToken = default) =>
        _db.Categorias.AddAsync(categoria, cancellationToken).AsTask();

    public async Task<IReadOnlyList<EspecieVegetal>> GetEspeciesAsync(
        string? search,
        Guid? categoriaId,
        bool soloActivas = true,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Especies
            .AsNoTracking()
            .Include(e => e.Categoria)
            .Where(e => !soloActivas || e.Activo);

        if (categoriaId.HasValue)
            query = query.Where(e => e.CategoriaId == categoriaId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var termino = search.Trim();
            query = query.Where(e =>
                EF.Functions.ILike(e.Sku, $"%{termino}%") ||
                EF.Functions.ILike(e.NombreComun, $"%{termino}%") ||
                EF.Functions.ILike(e.NombreCientifico, $"%{termino}%"));
        }

        return await query.OrderBy(e => e.NombreComun).ToListAsync(cancellationToken);
    }

    public Task<EspecieVegetal?> GetEspecieByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Especies.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<Guid?> GetEspecieIdByProductIdAsync(Guid productoId, CancellationToken cancellationToken = default) =>
        (from p in _db.ProductPlants.AsNoTracking()
         join e in _db.Especies.AsNoTracking() on p.Sku equals e.Sku
         where p.Id == productoId
         select (Guid?)e.Id)
        .FirstOrDefaultAsync(cancellationToken);

    public Task AddEspecieAsync(EspecieVegetal especie, CancellationToken cancellationToken = default) =>
        _db.Especies.AddAsync(especie, cancellationToken).AsTask();

    public async Task<IReadOnlyList<LoteCultivo>> GetLotesAsync(
        Guid? especieId,
        EstadoLote? estado,
        string? sector,
        int? proximosAVencerDias,
        CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = _db.Lotes
            .AsNoTracking()
            .Include(l => l.Especie)
            .AsQueryable();

        if (especieId.HasValue)
            query = query.Where(l => l.EspecieId == especieId.Value);
        if (estado.HasValue)
            query = query.Where(l => l.Estado == estado.Value);
        if (!string.IsNullOrWhiteSpace(sector))
            query = query.Where(l => EF.Functions.ILike(l.Sector, $"%{sector.Trim()}%"));
        if (proximosAVencerDias.HasValue)
            query = query.Where(l => l.FechaVencimiento <= hoy.AddDays(proximosAVencerDias.Value));

        return await query
            .OrderBy(l => l.FechaVencimiento)
            .ThenBy(l => l.CodigoLote)
            .ToListAsync(cancellationToken);
    }

    public Task<LoteCultivo?> GetLoteByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Lotes
            .Include(l => l.Especie)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    /// <summary>FEFO: lotes disponibles, no vencidos, ordenados por vencimiento.</summary>
    public async Task<IReadOnlyList<LoteCultivo>> GetLotesDisponiblesParaEspecieAsync(
        Guid especieId,
        CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _db.Lotes
            .Where(l =>
                l.EspecieId == especieId &&
                l.Estado == EstadoLote.DisponibleVenta &&
                l.FechaVencimiento >= hoy &&
                l.CantidadActual > 0)
            .OrderBy(l => l.FechaVencimiento)
            .ThenBy(l => l.CantidadActual)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Compensación: el lote exacto puede estar Agotado tras el descuento.</summary>
    public Task<LoteCultivo?> GetLoteByCodigoParaReintegroAsync(
        string codigoLote,
        Guid especieId,
        CancellationToken cancellationToken = default) =>
        _db.Lotes
            .FirstOrDefaultAsync(l =>
                l.CodigoLote == codigoLote.Trim() && l.EspecieId == especieId,
                cancellationToken);

    public Task AddLoteAsync(LoteCultivo lote, CancellationToken cancellationToken = default) =>
        _db.Lotes.AddAsync(lote, cancellationToken).AsTask();

    public async Task<IReadOnlyList<RegistroMerma>> GetRegistrosMermaAsync(
        Guid? loteId,
        CausaMerma? causa,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        CancellationToken cancellationToken = default)
    {
        var query = _db.RegistrosMerma
            .AsNoTracking()
            .Include(m => m.Lote)
            .AsQueryable();

        if (loteId.HasValue)
            query = query.Where(m => m.LoteId == loteId.Value);
        if (causa.HasValue)
            query = query.Where(m => m.Causa == causa.Value);
        if (fechaInicio.HasValue)
            query = query.Where(m => m.FechaRegistro >= fechaInicio.Value);
        if (fechaFin.HasValue)
            query = query.Where(m => m.FechaRegistro <= fechaFin.Value);

        return await query
            .OrderByDescending(m => m.FechaRegistro)
            .ToListAsync(cancellationToken);
    }

    public Task AddRegistroMermaAsync(RegistroMerma registro, CancellationToken cancellationToken = default) =>
        _db.RegistrosMerma.AddAsync(registro, cancellationToken).AsTask();

    public async Task<IReadOnlyList<ProductoInsumo>> GetProductosInsumoAsync(
        TipoInsumo? tipoInsumo,
        bool soloBajoStock,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ProductosInsumo
            .AsNoTracking()
            .Include(p => p.Categoria)
            .Where(p => p.Activo);

        if (tipoInsumo.HasValue)
            query = query.Where(p => p.TipoInsumo == tipoInsumo.Value);
        if (soloBajoStock)
            query = query.Where(p => p.StockActual <= p.StockMinimo);

        return await query.OrderBy(p => p.Nombre).ToListAsync(cancellationToken);
    }

    public Task<ProductoInsumo?> GetProductoInsumoByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.ProductosInsumo
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProductoInsumo>> GetProductosInsumoByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        if (idList.Count == 0)
            return Array.Empty<ProductoInsumo>();

        return await _db.ProductosInsumo
            .Where(p => idList.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }

    public Task AddProductoInsumoAsync(ProductoInsumo producto, CancellationToken cancellationToken = default) =>
        _db.ProductosInsumo.AddAsync(producto, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
