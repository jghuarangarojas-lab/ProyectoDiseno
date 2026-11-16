using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MsServices.Domain.Enums;
using MsServices.Infrastructure.Persistence;
using Xunit;

namespace MsServices.Tests;

public sealed class DbSeederTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServicesDbContext _db;

    public DbSeederTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ServicesDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new ServicesDbContext(options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task SeedAsync_DejaElCatalogoBaseYEsIdempotente()
    {
        await DbSeeder.SeedAsync(_db);

        var primera = _db.ServiciosCatalogo.AsNoTracking().ToList();
        Assert.Equal(8, primera.Count);
        Assert.Contains(primera, s => s.Categoria == CategoriaServicio.Paisajismo);
        Assert.Contains(primera, s => s.Categoria == CategoriaServicio.Mantenimiento);
        Assert.Contains(primera, s => s.Categoria == CategoriaServicio.ControlPlagas);
        Assert.All(primera, s => Assert.True(s.Activo));

        await DbSeeder.SeedAsync(_db);

        Assert.Equal(8, _db.ServiciosCatalogo.Count());
    }
}
