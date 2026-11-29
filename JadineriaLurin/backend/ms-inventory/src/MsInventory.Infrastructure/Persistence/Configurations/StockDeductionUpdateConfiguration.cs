using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MsInventory.Infrastructure.Persistence.Configurations;

public sealed class StockDeductionUpdateConfiguration : IEntityTypeConfiguration<StockDeductionUpdate>
{
    public void Configure(EntityTypeBuilder<StockDeductionUpdate> builder)
    {
        builder.HasNoKey();
        builder.ToView(null);

        builder.Property(update => update.StockAvailable).HasColumnName("stock_available");
        builder.Property(update => update.ConcurrencyToken).HasColumnName("concurrency_token");
    }
}
