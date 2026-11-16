using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Infrastructure.Persistence.Configurations;

public sealed class DetalleVentaConfiguration : IEntityTypeConfiguration<DetalleVenta>
{
    public void Configure(EntityTypeBuilder<DetalleVenta> builder)
    {
        builder.ToTable("sale_items");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id");

        builder.Property(d => d.VentaId).HasColumnName("sale_id").IsRequired();
        builder.HasIndex(d => d.VentaId);

        builder.Property(d => d.ProductoId).HasColumnName("product_id").IsRequired();
        builder.Property(d => d.Sku).HasColumnName("sku").HasMaxLength(50).IsRequired();
        builder.Property(d => d.ProductoNombre).HasColumnName("product_name").HasMaxLength(200).IsRequired();

        builder.Property(d => d.TipoItem)
            .HasColumnName("item_type")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.Cantidad).HasColumnName("quantity").IsRequired();
        builder.Property(d => d.PrecioUnitario).HasColumnName("unit_price").HasPrecision(12, 2);
        builder.Property(d => d.DescuentoItem).HasColumnName("item_discount").HasPrecision(12, 2);
        builder.Property(d => d.SubtotalItem).HasColumnName("item_subtotal").HasPrecision(12, 2);
    }
}
