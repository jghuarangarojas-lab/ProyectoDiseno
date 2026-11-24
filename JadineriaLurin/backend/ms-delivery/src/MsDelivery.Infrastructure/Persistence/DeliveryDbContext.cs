using Microsoft.EntityFrameworkCore;
using MsDelivery.Domain.Entities;

namespace MsDelivery.Infrastructure.Persistence;

public class DeliveryDbContext : DbContext
{
    public DeliveryDbContext(DbContextOptions<DeliveryDbContext> options) : base(options)
    {
    }

    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<DeliveryOrder> DeliveryOrders => Set<DeliveryOrder>();

    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<RutaDespacho> RutasDespacho => Set<RutaDespacho>();
    public DbSet<OrdenDespacho> OrdenesDespacho => Set<OrdenDespacho>();
    public DbSet<PruebaEntrega> PruebasEntrega => Set<PruebaEntrega>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("delivery");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DeliveryDbContext).Assembly);
    }
}
