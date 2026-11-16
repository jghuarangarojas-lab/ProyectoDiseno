using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MsCommercial.Infrastructure.Persistence;

public sealed class CommercialDbContextFactory : IDesignTimeDbContextFactory<CommercialDbContext>
{
    private const string DefaultConnection =
        "Host=localhost;Port=5432;Database=lurin_smart;Username=postgres;Password=postgre";

    public CommercialDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("LURIN_DESIGN_CONNECTION")
            ?? DefaultConnection;

        var options = new DbContextOptionsBuilder<CommercialDbContext>()
            .UseNpgsql(
                connection,
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "commercial"))
            .UseSnakeCaseNamingConvention()
            .Options;

        return new CommercialDbContext(options);
    }
}
