using Microsoft.EntityFrameworkCore;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using MsCommercial.Domain.ValueObjects;

namespace MsCommercial.Infrastructure.Persistence;

public static class CommercialDbContextSeed
{
    // Turno y cajero fijos para las ventas demo. No hay FK desde
    // sales.cash_register_id, así que el turno no necesita existir físicamente.
    private static readonly Guid DemoTurnoId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    private static readonly Guid DemoCajeroId = Guid.Parse("00000000-0000-0000-0000-000000000004");

    // IDs canónicos compartidos con ms-delivery: sus órdenes demo apuntan a
    // estas ventas reales en vez de GUIDs ficticios 33333333-....
    private static Guid SaleId(int sufijo) =>
        Guid.Parse($"77777777-7777-7777-7777-77777777{sufijo:0000}");

    /// <summary>
    /// Seed concurrente entre réplicas: un lock de transacción de PostgreSQL
    /// serializa la comprobación y las series se insertan con ON CONFLICT DO
    /// NOTHING. Así varias instancias pueden arrancar a la vez sin duplicados.
    /// </summary>
    public static async Task SeedAsync(CommercialDbContext dbContext, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(724001)", cancellationToken);

            await dbContext.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO commercial.invoice_series (series, last_number)
                VALUES ('B001', 0), ('F001', 0)
                ON CONFLICT (series) DO NOTHING
                """,
                cancellationToken);

            await SeedDemoSalesAsync(dbContext, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Ventas de demostración para que Planificación y el historial tengan datos
    /// reales de ms-commercial. Idempotente por código de venta.
    /// </summary>
    private static async Task SeedDemoSalesAsync(
        CommercialDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var demos = new[]
        {
            new DemoVenta("VEN-2026-0001", "María Gonzales", "12345678", 2,
                new DemoItem("V001", "Violeta Americana", TipoItem.PlantaLote, 3, 18.00m),
                new DemoItem("M001", "Maceta Cerámica 20cm", TipoItem.Insumo, 2, 15.00m)),
            new DemoVenta("VEN-2026-0002", "Carlos Ramírez", "23456789", 1,
                new DemoItem("R001", "Rosa Roja Maceta 15cm", TipoItem.PlantaLote, 2, 32.00m),
                new DemoItem("F001", "Fertilizante Orgánico 1kg", TipoItem.Insumo, 1, 24.00m)),
            new DemoVenta("VEN-2026-0003", "Lucía Mendoza", "34567890", 0,
                new DemoItem("S001", "Sustrato Universal 10L", TipoItem.Insumo, 4, 22.00m),
                new DemoItem("A001", "Aspersor de Riego 360°", TipoItem.Insumo, 1, 28.00m)),
            new DemoVenta("VEN-2026-0004", "Jorge Salazar", "45678901", -1,
                new DemoItem("C001", "Césped en Rollo (m²)", TipoItem.PlantaLote, 5, 9.90m),
                new DemoItem("T001", "Tijera de Poda Profesional", TipoItem.Insumo, 1, 12.50m)),
            new DemoVenta("VEN-2026-0005", "Ana Quispe", "56789012", -2,
                new DemoItem("V001", "Violeta Americana", TipoItem.PlantaLote, 5, 18.00m),
                new DemoItem("F001", "Fertilizante Orgánico 1kg", TipoItem.Insumo, 2, 24.00m)),
            new DemoVenta("VEN-2026-0006", "Pedro Rojas", "67890123", -3,
                new DemoItem("M001", "Maceta Cerámica 20cm", TipoItem.Insumo, 6, 15.00m),
                new DemoItem("S001", "Sustrato Universal 10L", TipoItem.Insumo, 3, 22.00m))
        };

        // Ventas de despacho: OD-0001..OD-0023. Los sufijos 3301-3315 y
        // 0401-0408 coinciden con los IDs que ms-delivery usa en sus órdenes.
        var codigosDespacho = Enumerable.Range(1, 23).Select(numero => $"OD-{numero:0000}");
        var codigos = demos.Select(sale => sale.Codigo).Concat(codigosDespacho).ToList();
        var existentes = await dbContext.Ventas
            .Where(sale => codigos.Contains(sale.CodigoVenta))
            .Select(sale => sale.CodigoVenta)
            .ToListAsync(cancellationToken);

        foreach (var demo in demos.Where(sale => !existentes.Contains(sale.Codigo)))
        {
            var items = demo.Items.Select(item => new ItemVentaInput(
                Guid.NewGuid(),
                item.Sku,
                item.Nombre,
                item.Tipo,
                item.Cantidad,
                item.Precio)).ToList();

            var venta = Venta.Crear(
                codigoVenta: demo.Codigo,
                cajaTurnoId: DemoTurnoId,
                cajeroId: DemoCajeroId,
                clienteId: null,
                clienteNombre: demo.Cliente,
                clienteTipoDoc: ClienteTipoDoc.DNI,
                clienteNumeroDoc: demo.Documento,
                tipoVenta: TipoVenta.Minorista,
                medioPago: MedioPago.Efectivo,
                montoRecibido: 1000m,
                requiereEnvio: true,
                items: items,
                politicaMayorista: DescuentoMayorista.SinDescuento,
                fechaVenta: now.AddDays(demo.DiasAtras));

            await dbContext.Ventas.AddAsync(venta, cancellationToken);
        }

        for (var numero = 1; numero <= 23; numero++)
        {
            var codigo = $"OD-{numero:0000}";
            if (existentes.Contains(codigo))
            {
                continue;
            }

            var sufijo = numero <= 15 ? 3300 + numero : 400 + (numero - 15);
            var plantilla = demos[(numero - 1) % demos.Length];
            var items = plantilla.Items.Select(item => new ItemVentaInput(
                Guid.NewGuid(),
                item.Sku,
                item.Nombre,
                item.Tipo,
                item.Cantidad,
                item.Precio)).ToList();

            var venta = Venta.Crear(
                codigoVenta: codigo,
                cajaTurnoId: DemoTurnoId,
                cajeroId: DemoCajeroId,
                clienteId: null,
                clienteNombre: $"Cliente {codigo}",
                clienteTipoDoc: ClienteTipoDoc.DNI,
                clienteNumeroDoc: (10_000_000 + numero).ToString(),
                tipoVenta: TipoVenta.Minorista,
                medioPago: MedioPago.Efectivo,
                montoRecibido: 1000m,
                requiereEnvio: true,
                items: items,
                politicaMayorista: DescuentoMayorista.SinDescuento,
                fechaVenta: now.AddDays(-(numero % 6)),
                id: SaleId(sufijo));

            await dbContext.Ventas.AddAsync(venta, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record DemoVenta(
        string Codigo,
        string Cliente,
        string Documento,
        int DiasAtras,
        params DemoItem[] Items);

    private sealed record DemoItem(
        string Sku,
        string Nombre,
        TipoItem Tipo,
        int Cantidad,
        decimal Precio);
}
