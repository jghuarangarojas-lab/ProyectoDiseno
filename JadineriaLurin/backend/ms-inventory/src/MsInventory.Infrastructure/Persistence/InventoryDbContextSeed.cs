using Microsoft.EntityFrameworkCore;
using MsInventory.Domain.Entities;
using MsInventory.Domain.Enums;

namespace MsInventory.Infrastructure.Persistence;

public static class InventoryDbContextSeed
{
    public static async Task SeedAsync(InventoryDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var products = new[]
        {
            new ProductPlant { Id = Guid.NewGuid(), Sku = "V001", CommonName = "Violeta Americana", ImageUrl = "/images/productos/v001.svg", Category = "Plantas", StockAvailable = 40, StockMinimum = 10, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "R001", CommonName = "Rosa Roja Maceta 15cm", ImageUrl = "/images/productos/r001.svg", Category = "Plantas", StockAvailable = 8, StockMinimum = 12, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "F001", CommonName = "Fertilizante Orgánico 1kg", ImageUrl = "/images/productos/fertilizante-organico.svg", Category = "Insumos", StockAvailable = 25, StockMinimum = 15, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "M001", CommonName = "Maceta Cerámica 20cm", ImageUrl = "/images/productos/m001.svg", Category = "Macetas", StockAvailable = 5, StockMinimum = 8, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "S001", CommonName = "Sustrato Universal 10L", ImageUrl = "/images/productos/sustrato-universal.svg", Category = "Insumos", StockAvailable = 60, StockMinimum = 20, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "T001", CommonName = "Tijera de Poda Profesional", ImageUrl = "/images/productos/t001.svg", Category = "Herramientas", StockAvailable = 15, StockMinimum = 5, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "A001", CommonName = "Aspersor de Riego 360°", ImageUrl = "/images/productos/a001.svg", Category = "Riego", StockAvailable = 30, StockMinimum = 10, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "C001", CommonName = "Césped en Rollo (m²)", ImageUrl = "/images/productos/c001.svg", Category = "Plantas", StockAvailable = 120, StockMinimum = 40, CreatedAt = now, UpdatedAt = now },

            // Catálogo ampliado. SKUs únicos; categorías ya existentes en la BD.
            new ProductPlant { Id = Guid.NewGuid(), Sku = "V002", CommonName = "Violeta Africana Maceta 12cm", ImageUrl = "/images/productos/v002.svg", Category = "Plantas", StockAvailable = 35, StockMinimum = 10, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "V003", CommonName = "Geranio Rojo Maceta 15cm", ImageUrl = "/images/productos/v003.svg", Category = "Plantas", StockAvailable = 28, StockMinimum = 10, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "R002", CommonName = "Rosa Blanca Maceta 15cm", ImageUrl = "/images/productos/r002.svg", Category = "Plantas", StockAvailable = 18, StockMinimum = 12, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "R003", CommonName = "Rosal Enano Maceta 20cm", ImageUrl = "/images/productos/r003.svg", Category = "Plantas", StockAvailable = 12, StockMinimum = 8, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "C002", CommonName = "Césped Bermuda (m²)", ImageUrl = "/images/productos/c002.svg", Category = "Plantas", StockAvailable = 90, StockMinimum = 30, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "C003", CommonName = "Césped Pasto Argentino (m²)", ImageUrl = "/images/productos/c003.svg", Category = "Plantas", StockAvailable = 75, StockMinimum = 30, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "F002", CommonName = "Fertilizante NPK 15-15-15 1kg", ImageUrl = "/images/productos/fertilizante-npk.svg", Category = "Insumos", StockAvailable = 30, StockMinimum = 15, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "F003", CommonName = "Abono Compostado 5kg", ImageUrl = "/images/productos/abono-compostado.svg", Category = "Insumos", StockAvailable = 22, StockMinimum = 10, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "F004", CommonName = "Humus de Lombriz 2kg", ImageUrl = "/images/productos/humus-lombriz.svg", Category = "Insumos", StockAvailable = 26, StockMinimum = 12, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "S002", CommonName = "Sustrato para Orquídeas 5L", ImageUrl = "/images/productos/sustrato-orquideas.svg", Category = "Insumos", StockAvailable = 24, StockMinimum = 10, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "S003", CommonName = "Tierra Negra Enriquecida 20L", ImageUrl = "/images/productos/tierra-negra.svg", Category = "Insumos", StockAvailable = 45, StockMinimum = 15, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "S004", CommonName = "Perlita Agrícola 1L", ImageUrl = "/images/productos/perlita-agricola.svg", Category = "Insumos", StockAvailable = 33, StockMinimum = 12, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "M002", CommonName = "Maceta Plástica 25cm", ImageUrl = "/images/productos/m002.svg", Category = "Macetas", StockAvailable = 40, StockMinimum = 12, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "M003", CommonName = "Maceta Cerámica 30cm con Platillo", ImageUrl = "/images/productos/m003.svg", Category = "Macetas", StockAvailable = 14, StockMinimum = 8, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "M004", CommonName = "Maceta Colgante 18cm", ImageUrl = "/images/productos/m004.svg", Category = "Macetas", StockAvailable = 20, StockMinimum = 8, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "T002", CommonName = "Pala de Jardín Acero Inoxidable", ImageUrl = "/images/productos/t002.svg", Category = "Herramientas", StockAvailable = 18, StockMinimum = 6, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "T003", CommonName = "Rastrillo de Jardín 14 Dientes", ImageUrl = "/images/productos/t003.svg", Category = "Herramientas", StockAvailable = 16, StockMinimum = 6, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "T004", CommonName = "Regadera Plástica 5L", ImageUrl = "/images/productos/t004.svg", Category = "Herramientas", StockAvailable = 22, StockMinimum = 8, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "A002", CommonName = "Manguera de Riego 15m", ImageUrl = "/images/productos/a002.svg", Category = "Riego", StockAvailable = 24, StockMinimum = 8, CreatedAt = now, UpdatedAt = now },
            new ProductPlant { Id = Guid.NewGuid(), Sku = "A003", CommonName = "Kit Goteros de Riego (x10)", ImageUrl = "/images/productos/a003.svg", Category = "Riego", StockAvailable = 50, StockMinimum = 15, CreatedAt = now, UpdatedAt = now }
        };

        // Guard por SKU en vez de guard global: permite ampliar el catálogo en una
        // BD ya sembrada sin duplicar los productos existentes (índice único de Sku).
        var existingProducts = await dbContext.ProductPlants
            .Select(product => new { product.Id, product.Sku, product.ImageUrl })
            .ToListAsync(cancellationToken);
        var existingSkuSet = new HashSet<string>(existingProducts.Select(product => product.Sku), StringComparer.OrdinalIgnoreCase);

        // Las imágenes de los insumos se migran de /images/*.jpg (inexistentes)
        // a assets SVG locales, incluso en BD ya sembradas.
        foreach (var product in products)
        {
            var existente = existingProducts.FirstOrDefault(item =>
                string.Equals(item.Sku, product.Sku, StringComparison.OrdinalIgnoreCase));
            if (existente is not null && !string.Equals(existente.ImageUrl, product.ImageUrl, StringComparison.Ordinal))
            {
                var entity = await dbContext.ProductPlants.FirstOrDefaultAsync(
                    product => product.Id == existente.Id, cancellationToken);
                if (entity is not null)
                {
                    entity.ImageUrl = product.ImageUrl;
                    entity.UpdatedAt = now;
                }
            }
        }

        // Persistir antes de que SeedPhysicalCatalogAsync lea el catálogo legacy.
        await dbContext.SaveChangesAsync(cancellationToken);

        var nuevos = products.Where(product => !existingSkuSet.Contains(product.Sku)).ToList();
        if (nuevos.Count > 0)
        {
            dbContext.ProductPlants.AddRange(nuevos);

            // Entradas de stock solo para los productos recién sembrados, para no
            // duplicar movimientos en arranques posteriores.
            var bySku = nuevos.ToDictionary(product => product.Sku, StringComparer.OrdinalIgnoreCase);
            var entries = new List<InventoryEntry>();

            void AddEntry(string sku, decimal quantity, string supplier, int daysAgo, int? monthsAhead = null)
            {
                if (!bySku.TryGetValue(sku, out var product))
                    return;

                entries.Add(new InventoryEntry
                {
                    Id = Guid.NewGuid(),
                    ProductId = product.Id,
                    Quantity = quantity,
                    Supplier = supplier,
                    EntryDate = now.AddDays(-daysAgo),
                    ExpirationDate = monthsAhead.HasValue ? now.AddMonths(monthsAhead.Value) : null,
                    CreatedAt = now.AddDays(-daysAgo)
                });
            }

            AddEntry("V001", 60, "Vivero Los Álamos", 20);
            AddEntry("R001", 24, "Vivero Los Álamos", 12);
            AddEntry("F001", 40, "AgroInsumos Lurín", 30, 10);
            AddEntry("M001", 18, "Cerámicas del Sur", 8);
            AddEntry("S001", 80, "AgroInsumos Lurín", 5, 18);
            AddEntry("A001", 50, "RiegoTech Perú", 3);

            foreach (var product in nuevos.Where(product => !entries.Any(entry => entry.ProductId == product.Id)))
            {
                entries.Add(new InventoryEntry
                {
                    Id = Guid.NewGuid(),
                    ProductId = product.Id,
                    Quantity = product.StockAvailable,
                    Supplier = "Proveedor General",
                    EntryDate = now,
                    ExpirationDate = null,
                    CreatedAt = now
                });
            }

            dbContext.InventoryEntries.AddRange(entries);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await SeedPhysicalCatalogAsync(dbContext, cancellationToken);
    }

    /// <summary>
    /// Semilla del catálogo físico exigido por el nuevo contrato. Se guía por SKU
    /// para ser idempotente y reutiliza el catálogo legacy ya cargado.
    /// </summary>
    private static async Task SeedPhysicalCatalogAsync(InventoryDbContext dbContext, CancellationToken cancellationToken)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);

        var categoriaPlantas = await GetOrCreateCategoriaAsync(dbContext, "Plantas", TipoCatalogo.Planta, cancellationToken);
        var categoriaInsumos = await GetOrCreateCategoriaAsync(dbContext, "Insumos", TipoCatalogo.Insumo, cancellationToken);

        var legacy = await dbContext.ProductPlants.AsNoTracking().ToListAsync(cancellationToken);
        var skusEspecies = await dbContext.Especies.Select(e => e.Sku).ToListAsync(cancellationToken);
        var skusInsumos = await dbContext.ProductosInsumo.Select(p => p.Sku).ToListAsync(cancellationToken);
        var codigosLote = await dbContext.Lotes.Select(l => l.CodigoLote).ToListAsync(cancellationToken);

        var scientificNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["V001"] = "Viola odorata",
            ["V002"] = "Saintpaulia ionantha",
            ["V003"] = "Pelargonium hortorum",
            ["R001"] = "Rosa moschata",
            ["R002"] = "Rosa alba",
            ["R003"] = "Rosa chinensis minima",
            ["C001"] = "Cynodon dactylon",
            ["C002"] = "Cynodon dactylon var. Bermuda",
            ["C003"] = "Paspalum notatum"
        };

        foreach (var product in legacy.Where(p => p.Category == "Plantas"))
        {
            if (skusEspecies.Contains(product.Sku, StringComparer.OrdinalIgnoreCase))
                continue;

            var especie = EspecieVegetal.Crear(
                categoriaPlantas.Id,
                product.Sku,
                product.CommonName,
                scientificNames.TryGetValue(product.Sku, out var scientific) ? scientific : $"{product.CommonName} sp.",
                TipoPlanta.Ornamental,
                45,
                Math.Max(1, Math.Round(product.StockAvailable / 4, 2)),
                product.ImageUrl);

            dbContext.Especies.Add(especie);

            // Un lote vigente por especie; el lote R001 vence en 7 días para
            // exponer el semáforo ámbar y las alertas de vencimiento.
            var diasVencimiento = product.Sku == "R001" ? 7 : 45;
            var codigo = $"L-{product.Sku}-{hoy:yyyyMM}";
            if (!codigosLote.Contains(codigo, StringComparer.OrdinalIgnoreCase))
            {
                dbContext.Lotes.Add(LoteCultivo.Crear(
                    codigo,
                    especie.Id,
                    (int)Math.Max(1, product.StockAvailable),
                    hoy.AddDays(-30),
                    hoy.AddDays(diasVencimiento),
                    EstadoLote.DisponibleVenta,
                    product.Sku.StartsWith("R") ? "B" : "A",
                    "Nave 1",
                    $"Mesa {product.Sku}"));
            }
        }

        foreach (var product in legacy.Where(p => p.Category != "Plantas"))
        {
            if (skusInsumos.Contains(product.Sku, StringComparer.OrdinalIgnoreCase))
                continue;

            var tipo = MapTipoInsumo(product.Sku, product.Category);
            dbContext.ProductosInsumo.Add(ProductoInsumo.Crear(
                categoriaInsumos.Id,
                product.Sku,
                product.CommonName,
                tipo,
                product.StockAvailable,
                product.StockMinimum,
                Math.Max(1, Math.Round(product.StockAvailable / 10, 2)),
                tipo == TipoInsumo.Sustrato || tipo == TipoInsumo.Fertilizante ? "kg" : "unidad",
                tipo == TipoInsumo.Agroquimico ? hoy.AddMonths(6) : null,
                product.ImageUrl));
        }

        // El catálogo físico y el catálogo POS deben usar la misma carpeta de
        // imágenes, también en bases ya sembradas.
        var imagenesLegacy = legacy.ToDictionary(product => product.Sku, StringComparer.OrdinalIgnoreCase);

        foreach (var especie in await dbContext.Especies.ToListAsync(cancellationToken))
        {
            if (imagenesLegacy.TryGetValue(especie.Sku, out var producto) &&
                !string.Equals(especie.ImagenUrl, producto.ImageUrl, StringComparison.Ordinal))
            {
                especie.ImagenUrl = producto.ImageUrl;
            }
        }

        foreach (var insumo in await dbContext.ProductosInsumo.ToListAsync(cancellationToken))
        {
            if (imagenesLegacy.TryGetValue(insumo.Sku, out var producto) &&
                !string.Equals(insumo.ImagenUrl, producto.ImageUrl, StringComparison.Ordinal))
            {
                insumo.ImagenUrl = producto.ImageUrl;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Categoria> GetOrCreateCategoriaAsync(
        InventoryDbContext dbContext,
        string nombre,
        TipoCatalogo tipo,
        CancellationToken cancellationToken)
    {
        var categoria = await dbContext.Categorias.FirstOrDefaultAsync(c => c.Nombre == nombre, cancellationToken);
        if (categoria is not null)
            return categoria;

        categoria = Categoria.Crear(nombre, tipo);
        dbContext.Categorias.Add(categoria);
        await dbContext.SaveChangesAsync(cancellationToken);
        return categoria;
    }

    private static TipoInsumo MapTipoInsumo(string sku, string categoria)
    {
        var prefix = sku.Length > 0 ? char.ToUpperInvariant(sku[0]) : ' ';
        return prefix switch
        {
            'S' => TipoInsumo.Sustrato,
            'M' => TipoInsumo.Maceta,
            'F' => TipoInsumo.Fertilizante,
            'A' => TipoInsumo.Agroquimico,
            'T' => TipoInsumo.Herramienta,
            _ => categoria.Contains("Maceta", StringComparison.OrdinalIgnoreCase)
                ? TipoInsumo.Maceta
                : TipoInsumo.Herramienta
        };
    }
}
