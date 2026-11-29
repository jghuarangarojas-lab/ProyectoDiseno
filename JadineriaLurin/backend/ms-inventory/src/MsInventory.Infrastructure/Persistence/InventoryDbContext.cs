using Microsoft.EntityFrameworkCore;
using MsInventory.Domain.Entities;

namespace MsInventory.Infrastructure.Persistence;

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options)
    {
    }

    // Modelo legacy (conservado para los contratos ya consumidos por POS).
    public DbSet<ProductPlant> ProductPlants => Set<ProductPlant>();
    public DbSet<InventoryEntry> InventoryEntries => Set<InventoryEntry>();
    public DbSet<MermaRecord> MermaRecords => Set<MermaRecord>();

    // Catálogo físico: categorías, especies, lotes, mermas e insumos.
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<EspecieVegetal> Especies => Set<EspecieVegetal>();
    public DbSet<LoteCultivo> Lotes => Set<LoteCultivo>();
    public DbSet<RegistroMerma> RegistrosMerma => Set<RegistroMerma>();
    public DbSet<ProductoInsumo> ProductosInsumo => Set<ProductoInsumo>();

    // Proyección sin clave para el RETURNING de los UPDATE condicionales.
    public DbSet<StockDeductionUpdate> StockDeductionUpdates => Set<StockDeductionUpdate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("inventory");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
    }
}
