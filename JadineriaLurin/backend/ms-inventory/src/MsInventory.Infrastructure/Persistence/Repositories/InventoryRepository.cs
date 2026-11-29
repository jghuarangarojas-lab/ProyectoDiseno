using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MsInventory.Domain.Abstractions;
using MsInventory.Domain.Entities;
using MsInventory.Domain.Enums;
using MsInventory.Infrastructure.Persistence;

namespace MsInventory.Infrastructure.Persistence.Repositories;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly InventoryDbContext _dbContext;

    public InventoryRepository(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ProductPlant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.ProductPlants
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<ProductPlant?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default) =>
        _dbContext.ProductPlants
            .FirstOrDefaultAsync(p => EF.Functions.ILike(p.Sku, sku), cancellationToken);

    public async Task<IReadOnlyList<ProductPlant>> SearchAsync(
        string? name,
        string? category,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ProductPlants.AsNoTracking();

        if (!string.IsNullOrEmpty(category))
            query = query.Where(p => EF.Functions.ILike(p.Category, $"%{EscapeLikeParameter(category)}%"));

        var candidatos = await query
            .OrderBy(p => p.CommonName)
            .ToListAsync(cancellationToken);

        // El filtro de texto se aplica en memoria para poder normalizar acentos,
        // ñ y buscar también por SKU (ILIKE de PostgreSQL es sensible a acentos
        // y antes solo miraba CommonName, por eso "V001" no devolvía nada).
        if (!string.IsNullOrEmpty(name))
        {
            var termino = NormalizeForSearch(name);
            candidatos = candidatos
                .Where(p =>
                    NormalizeForSearch(p.CommonName).Contains(termino, StringComparison.Ordinal) ||
                    NormalizeForSearch(p.Sku).Contains(termino, StringComparison.Ordinal))
                .ToList();
        }

        return candidatos.Skip(skip).Take(take).ToList();
    }

    public async Task<IReadOnlyList<ProductPlant>> GetBelowMinimumAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.ProductPlants
            .AsNoTracking()
            .Where(p => p.StockAvailable < p.StockMinimum)
            .OrderBy(p => p.StockAvailable / p.StockMinimum)
            .ThenBy(p => p.CommonName)
            .ToListAsync(cancellationToken);

    public Task AddProductAsync(ProductPlant product, CancellationToken cancellationToken = default)
    {
        _dbContext.ProductPlants.Add(product);
        return Task.CompletedTask;
    }

    public Task AddEntryAsync(InventoryEntry entry, CancellationToken cancellationToken = default) =>
        _dbContext.InventoryEntries.AddAsync(entry, cancellationToken).AsTask();

    public Task AddMermaAsync(MermaRecord merma, CancellationToken cancellationToken = default) =>
        _dbContext.MermaRecords.AddAsync(merma, cancellationToken).AsTask();

    public Task<MermaRecord?> GetMermaByIdAsync(Guid mermaId, CancellationToken cancellationToken = default) =>
        _dbContext.MermaRecords
            .Include(m => m.Product)
            .FirstOrDefaultAsync(m => m.Id == mermaId, cancellationToken);

    public async Task<IReadOnlyList<MermaRecord>> GetMermasAsync(
        Guid? productId,
        ManagerReviewStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MermaRecord> query = _dbContext.MermaRecords
            .AsNoTracking()
            .Include(m => m.Product);

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);

        if (status.HasValue)
            query = query.Where(m => m.ManagerReviewStatus == status.Value);

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private static string EscapeLikeParameter(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>Quita acentos y ñ, y pasa a minúsculas para búsquedas tolerantes.</summary>
    private static string NormalizeForSearch(string value) =>
        new string(value
            .Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            .ToArray())
            .Replace('ñ', 'n')
            .Replace('Ñ', 'N')
            .ToLowerInvariant();
}
