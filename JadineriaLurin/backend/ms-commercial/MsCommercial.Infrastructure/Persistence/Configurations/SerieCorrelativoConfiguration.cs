using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Infrastructure.Persistence.Configurations;

public sealed class SerieCorrelativoConfiguration : IEntityTypeConfiguration<SerieCorrelativo>
{
    public void Configure(EntityTypeBuilder<SerieCorrelativo> builder)
    {
        builder.ToTable("invoice_series");

        builder.HasKey(s => s.Serie);
        builder.Property(s => s.Serie).HasColumnName("series").HasMaxLength(10);
        builder.Property(s => s.UltimoNumero).HasColumnName("last_number").IsRequired();
    }
}
