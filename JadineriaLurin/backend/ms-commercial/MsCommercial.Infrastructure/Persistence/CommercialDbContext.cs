using Microsoft.EntityFrameworkCore;
using MsCommercial.Application.Abstractions;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Infrastructure.Persistence;

public class CommercialDbContext : DbContext
{
    public CommercialDbContext(DbContextOptions<CommercialDbContext> options) : base(options)
    {
    }

    public DbSet<CajaTurno> CajaTurnos => Set<CajaTurno>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetalleVentas => Set<DetalleVenta>();
    public DbSet<Comprobante> Comprobantes => Set<Comprobante>();
    public DbSet<SerieCorrelativo> SerieCorrelativos => Set<SerieCorrelativo>();
    public DbSet<PendingDeliveryRecord> IdempotencyReceipts => Set<PendingDeliveryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("commercial");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CommercialDbContext).Assembly);
    }
}
