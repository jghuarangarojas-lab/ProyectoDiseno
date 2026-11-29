using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsCommercial.Application.Abstractions;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Persistence.Configurations;

/// <summary>
/// Recibo de idempotencia compartido por todas las réplicas del POS. La clave
/// única de idempotency_key decide la carrera entre cajeros, igual que el
/// índice único de sale_code decide la carrera por el correlativo.
/// </summary>
public sealed class IdempotencyReceiptConfiguration : IEntityTypeConfiguration<PendingDeliveryRecord>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<PendingDeliveryRecord> builder)
    {
        builder.ToTable("idempotency_receipts");

        builder.HasKey(record => record.VentaId);
        builder.Property(record => record.VentaId).HasColumnName("sale_id");

        builder.Property(record => record.IdempotencyKey)
            .HasColumnName("idempotency_key")
            .HasMaxLength(200);
        builder.HasIndex(record => record.IdempotencyKey)
            .IsUnique()
            .HasFilter("idempotency_key IS NOT NULL");

        builder.Property(record => record.PayloadHash).HasColumnName("payload_hash").HasMaxLength(64);
        builder.Property(record => record.EstadoVenta)
            .HasColumnName("sale_status")
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(record => record.DeliveryRequest)
            .HasColumnName("delivery_request")
            .HasColumnType("jsonb")
            .HasConversion(
                value => value == null ? null : JsonSerializer.Serialize(value, JsonOptions),
                value => string.IsNullOrWhiteSpace(value)
                    ? null
                    : JsonSerializer.Deserialize<DeliveryFromSaleRequest>(value, JsonOptions));

        builder.Property(record => record.DeliveryError).HasColumnName("delivery_error").HasColumnType("text");
        builder.Property(record => record.DeliveryOrderId).HasColumnName("delivery_order_id");
        builder.Property(record => record.Attempts).HasColumnName("attempts").IsRequired();
        builder.Property(record => record.NextAttemptAtUtc).HasColumnName("next_attempt_at").IsRequired();
        builder.Property(record => record.UpdatedAtUtc).HasColumnName("updated_at").IsRequired();
    }
}
