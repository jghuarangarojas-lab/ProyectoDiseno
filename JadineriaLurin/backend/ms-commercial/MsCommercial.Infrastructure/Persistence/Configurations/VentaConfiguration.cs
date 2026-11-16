using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Infrastructure.Persistence.Configurations;

public sealed class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("sales");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("id");

        builder.Property(v => v.CodigoVenta).HasColumnName("sale_code").HasMaxLength(40).IsRequired();
        builder.HasIndex(v => v.CodigoVenta).IsUnique();

        builder.Property(v => v.CajaTurnoId).HasColumnName("cash_register_id").IsRequired();
        builder.HasIndex(v => v.CajaTurnoId);

        builder.Property(v => v.FechaVenta).HasColumnName("sold_at").IsRequired();
        builder.HasIndex(v => v.FechaVenta);

        builder.Property(v => v.ClienteId).HasColumnName("customer_id");
        builder.Property(v => v.ClienteNombre).HasColumnName("customer_name").HasMaxLength(200).IsRequired();

        builder.Property(v => v.ClienteTipoDoc)
            .HasColumnName("customer_document_type")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(v => v.ClienteNumeroDoc).HasColumnName("customer_document_number").HasMaxLength(20);
        builder.Property(v => v.CajeroId).HasColumnName("cashier_id").IsRequired();

        builder.Property(v => v.TipoVenta)
            .HasColumnName("sale_type")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(v => v.Subtotal).HasColumnName("subtotal").HasPrecision(12, 2);
        builder.Property(v => v.DescuentoTotal).HasColumnName("discount_total").HasPrecision(12, 2);
        builder.Property(v => v.Igv).HasColumnName("igv").HasPrecision(12, 2);
        builder.Property(v => v.Total).HasColumnName("total").HasPrecision(12, 2);

        builder.Property(v => v.MedioPago)
            .HasColumnName("payment_method")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(v => v.MontoRecibido).HasColumnName("amount_received").HasPrecision(12, 2);
        builder.Property(v => v.Vuelto).HasColumnName("change_amount").HasPrecision(12, 2);
        builder.Property(v => v.RequiereEnvio).HasColumnName("requires_delivery").IsRequired();

        builder.HasMany(v => v.Detalles)
            .WithOne()
            .HasForeignKey(d => d.VentaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.Comprobante)
            .WithOne(c => c.Venta)
            .HasForeignKey<Comprobante>(c => c.VentaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
