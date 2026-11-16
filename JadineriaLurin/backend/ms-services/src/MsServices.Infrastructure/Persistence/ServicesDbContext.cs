using Microsoft.EntityFrameworkCore;
using MsServices.Domain.Entities;

namespace MsServices.Infrastructure.Persistence;

public class ServicesDbContext : DbContext
{
    public ServicesDbContext(DbContextOptions<ServicesDbContext> options) : base(options)
    {
    }

    public DbSet<ServicioCatalogo> ServiciosCatalogo => Set<ServicioCatalogo>();
    public DbSet<ProyectoPaisajismo> ProyectosPaisajismo => Set<ProyectoPaisajismo>();
    public DbSet<ArchivoTecnico> ArchivosTecnicos => Set<ArchivoTecnico>();
    public DbSet<CuotaPago> CuotasPago => Set<CuotaPago>();
    public DbSet<Contrato> Contratos => Set<Contrato>();
    public DbSet<CitaMantenimiento> CitasMantenimiento => Set<CitaMantenimiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("services");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServicesDbContext).Assembly);
    }
}
