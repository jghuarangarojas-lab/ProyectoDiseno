using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Infrastructure.Persistence.Configurations;

public sealed class CajaTurnoConfiguration : IEntityTypeConfiguration<CajaTurno>
{
    public void Configure(EntityTypeBuilder<CajaTurno> builder)
    {
        builder.ToTable("cash_registers");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");

        builder.Property(c => c.CajeroId).HasColumnName("cashier_id").IsRequired();
        builder.HasIndex(c => c.CajeroId);

        builder.Property(c => c.FechaApertura).HasColumnName("opened_at").IsRequired();
        builder.Property(c => c.FechaCierre).HasColumnName("closed_at");

        builder.Property(c => c.MontoInicial).HasColumnName("initial_amount").HasPrecision(12, 2);
        builder.Property(c => c.TotalVentasEfectivo).HasColumnName("cash_sales_total").HasPrecision(12, 2);
        builder.Property(c => c.TotalVentasDigital).HasColumnName("digital_sales_total").HasPrecision(12, 2);
        builder.Property(c => c.MontoFinalReal).HasColumnName("final_amount").HasPrecision(12, 2);

        builder.Property(c => c.Estado)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(c => new { c.CajeroId, c.Estado });

        builder.Ignore(c => c.EstaAbierta);
        builder.Ignore(c => c.TotalVentas);
        builder.Ignore(c => c.MontoEsperadoEfectivo);
        builder.Ignore(c => c.Diferencia);
    }
}
