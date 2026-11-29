using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsCommercial.Domain.Entities;

namespace MsCommercial.Infrastructure.Persistence.Configurations;

public sealed class ComprobanteConfiguration : IEntityTypeConfiguration<Comprobante>
{
    public void Configure(EntityTypeBuilder<Comprobante> builder)
    {
        builder.ToTable("invoices");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");

        builder.Property(c => c.VentaId).HasColumnName("sale_id").IsRequired();
        builder.HasIndex(c => c.VentaId).IsUnique();

        builder.Property(c => c.Serie).HasColumnName("series").HasMaxLength(10).IsRequired();
        builder.Property(c => c.NumeroCorrelativo).HasColumnName("number").IsRequired();
        builder.HasIndex(c => new { c.Serie, c.NumeroCorrelativo }).IsUnique();

        builder.Property(c => c.Tipo)
            .HasColumnName("invoice_type")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.EstadoSunat)
            .HasColumnName("sunat_status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.XmlContent).HasColumnName("xml_content").HasColumnType("text");
        builder.Property(c => c.XmlDigestValue).HasColumnName("xml_digest").HasMaxLength(200);
        builder.Property(c => c.CdrResponse).HasColumnName("cdr_response").HasColumnType("text");
        builder.Property(c => c.ContingenciaMotivo).HasColumnName("contingency_reason").HasColumnType("text");
        builder.Property(c => c.SunatRetryAttempts).HasColumnName("sunat_retry_attempts").IsRequired();
        builder.Property(c => c.NextSunatRetryAtUtc).HasColumnName("next_sunat_retry_at");
        builder.Property(c => c.QrData).HasColumnName("qr_data").HasColumnType("text");
        builder.Property(c => c.PdfUrl).HasColumnName("pdf_url").HasMaxLength(500);
        builder.Property(c => c.FechaEmision).HasColumnName("issued_at").IsRequired();

        builder.Ignore(c => c.NumeroCompleto);
        builder.Ignore(c => c.PuedeReintentarse);
        builder.Ignore(c => c.TieneReintentoAutomaticoPendiente);
    }
}
