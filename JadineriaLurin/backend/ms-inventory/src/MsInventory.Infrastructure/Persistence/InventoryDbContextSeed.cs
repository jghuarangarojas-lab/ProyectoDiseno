using Microsoft.EntityFrameworkCore;
using MsInventory.Domain.Entities;

namespace MsInventory.Infrastructure.Persistence;

public static class InventoryDbContextSeed
{
    public static async Task SeedAsync(InventoryDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.ProductPlants.AnyAsync(cancellationToken))
            return;

        var now = DateTime.UtcNow;

        var products = new[]
        {
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "V001",
                CommonName = "Violeta Americana",
                ImageUrl = "/images/v001.jpg",
                Category = "Plantas",
                StockAvailable = 40,
                StockMinimum = 10,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "R001",
                CommonName = "Rosa Roja Maceta 15cm",
                ImageUrl = "/images/r001.jpg",
                Category = "Plantas",
                StockAvailable = 8,
                StockMinimum = 12,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "F001",
                CommonName = "Fertilizante Orgánico 1kg",
                ImageUrl = "/images/f001.jpg",
                Category = "Insumos",
                StockAvailable = 25,
                StockMinimum = 15,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "M001",
                CommonName = "Maceta Cerámica 20cm",
                ImageUrl = "/images/m001.jpg",
                Category = "Macetas",
                StockAvailable = 5,
                StockMinimum = 8,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "S001",
                CommonName = "Sustrato Universal 10L",
                ImageUrl = "/images/s001.jpg",
                Category = "Insumos",
                StockAvailable = 60,
                StockMinimum = 20,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "T001",
                CommonName = "Tijera de Poda Profesional",
                ImageUrl = "/images/t001.jpg",
                Category = "Herramientas",
                StockAvailable = 15,
                StockMinimum = 5,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "A001",
                CommonName = "Aspersor de Riego 360°",
                ImageUrl = "/images/a001.jpg",
                Category = "Riego",
                StockAvailable = 30,
                StockMinimum = 10,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProductPlant
            {
                Id = Guid.NewGuid(),
                Sku = "C001",
                CommonName = "Césped en Rollo (m²)",
                ImageUrl = "/images/c001.jpg",
                Category = "Plantas",
                StockAvailable = 120,
                StockMinimum = 40,
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        dbContext.ProductPlants.AddRange(products);

        dbContext.InventoryEntries.AddRange(
            new InventoryEntry
            {
                Id = Guid.NewGuid(),
                ProductId = products[0].Id,
                Quantity = 60,
                Supplier = "Vivero Los Álamos",
                EntryDate = now.AddDays(-20),
                ExpirationDate = null,
                CreatedAt = now.AddDays(-20)
            },
            new InventoryEntry
            {
                Id = Guid.NewGuid(),
                ProductId = products[1].Id,
                Quantity = 24,
                Supplier = "Vivero Los Álamos",
                EntryDate = now.AddDays(-12),
                ExpirationDate = null,
                CreatedAt = now.AddDays(-12)
            },
            new InventoryEntry
            {
                Id = Guid.NewGuid(),
                ProductId = products[2].Id,
                Quantity = 40,
                Supplier = "AgroInsumos Lurín",
                EntryDate = now.AddDays(-30),
                ExpirationDate = now.AddMonths(10),
                CreatedAt = now.AddDays(-30)
            },
            new InventoryEntry
            {
                Id = Guid.NewGuid(),
                ProductId = products[3].Id,
                Quantity = 18,
                Supplier = "Cerámicas del Sur",
                EntryDate = now.AddDays(-8),
                ExpirationDate = null,
                CreatedAt = now.AddDays(-8)
            },
            new InventoryEntry
            {
                Id = Guid.NewGuid(),
                ProductId = products[4].Id,
                Quantity = 80,
                Supplier = "AgroInsumos Lurín",
                EntryDate = now.AddDays(-5),
                ExpirationDate = now.AddMonths(18),
                CreatedAt = now.AddDays(-5)
            },
            new InventoryEntry
            {
                Id = Guid.NewGuid(),
                ProductId = products[6].Id,
                Quantity = 50,
                Supplier = "RiegoTech Perú",
                EntryDate = now.AddDays(-3),
                ExpirationDate = null,
                CreatedAt = now.AddDays(-3)
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
