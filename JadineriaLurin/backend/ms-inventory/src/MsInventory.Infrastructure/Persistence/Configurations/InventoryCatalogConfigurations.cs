using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsInventory.Domain.Entities;

namespace MsInventory.Infrastructure.Persistence.Configurations;

public sealed class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("categorias");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nombre).HasMaxLength(120).IsRequired();
        builder.HasIndex(c => c.Nombre).IsUnique();
        builder.Property(c => c.Descripcion).HasMaxLength(300);
        builder.Property(c => c.TipoCatalogo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.Activo).IsRequired();
    }
}

public sealed class EspecieVegetalConfiguration : IEntityTypeConfiguration<EspecieVegetal>
{
    public void Configure(EntityTypeBuilder<EspecieVegetal> builder)
    {
        builder.ToTable("especies_vegetales");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Sku).HasMaxLength(50).IsRequired();
        builder.HasIndex(e => e.Sku).IsUnique();
        builder.Property(e => e.NombreComun).HasMaxLength(200).IsRequired();
        builder.HasIndex(e => e.NombreComun);
        builder.Property(e => e.NombreCientifico).HasMaxLength(200).IsRequired();
        builder.Property(e => e.TipoPlanta).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(e => e.TiempoMaduracionDias).IsRequired();
        builder.Property(e => e.PrecioUnitario).HasPrecision(18, 2).IsRequired();
        builder.Property(e => e.ImagenUrl).HasMaxLength(500);
        builder.Property(e => e.Activo).IsRequired();

        builder.HasOne(e => e.Categoria)
            .WithMany(c => c.Especies)
            .HasForeignKey(e => e.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LoteCultivoConfiguration : IEntityTypeConfiguration<LoteCultivo>
{
    public void Configure(EntityTypeBuilder<LoteCultivo> builder)
    {
        builder.ToTable("lotes_cultivo");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.CodigoLote).HasMaxLength(80).IsRequired();
        builder.HasIndex(l => l.CodigoLote).IsUnique();
        builder.Property(l => l.Estado).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(l => l.Sector).HasMaxLength(80).IsRequired();
        builder.Property(l => l.NaveInvernadero).HasMaxLength(80).IsRequired();
        builder.Property(l => l.MesaBancal).HasMaxLength(80).IsRequired();
        builder.HasIndex(l => l.EspecieId);
        builder.HasIndex(l => l.Estado);
        builder.HasIndex(l => l.FechaVencimiento);

        builder.HasOne(l => l.Especie)
            .WithMany(e => e.Lotes)
            .HasForeignKey(l => l.EspecieId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RegistroMermaConfiguration : IEntityTypeConfiguration<RegistroMerma>
{
    public void Configure(EntityTypeBuilder<RegistroMerma> builder)
    {
        builder.ToTable("registros_merma");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.CantidadAfectada).IsRequired();
        builder.Property(m => m.Causa).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(m => m.FechaRegistro).IsRequired();
        // Trazabilidad fitosanitaria: columna NOT NULL en base de datos.
        builder.Property(m => m.EvidenciaFotograficaUrl).HasMaxLength(1000).IsRequired();
        builder.Property(m => m.Observaciones).HasMaxLength(1000);
        builder.Property(m => m.RegistradoPorUserId).IsRequired();
        builder.HasIndex(m => m.LoteId);
        builder.HasIndex(m => m.FechaRegistro);

        builder.HasOne(m => m.Lote)
            .WithMany(l => l.RegistrosMerma)
            .HasForeignKey(m => m.LoteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ProductoInsumoConfiguration : IEntityTypeConfiguration<ProductoInsumo>
{
    public void Configure(EntityTypeBuilder<ProductoInsumo> builder)
    {
        builder.ToTable("productos_insumo");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Sku).HasMaxLength(50).IsRequired();
        builder.HasIndex(p => p.Sku).IsUnique();
        builder.Property(p => p.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(p => p.TipoInsumo).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(p => p.StockActual).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.StockMinimo).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.PrecioUnitario).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.UnidadMedida).HasMaxLength(30).IsRequired();
        builder.Property(p => p.ImagenUrl).HasMaxLength(500);
        builder.Property(p => p.Activo).IsRequired();
        builder.HasIndex(p => p.TipoInsumo);

        builder.Ignore(p => p.EstaBajoStockMinimo);
        builder.Ignore(p => p.LowStockEvent);

        builder.HasOne(p => p.Categoria)
            .WithMany(c => c.Insumos)
            .HasForeignKey(p => p.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
