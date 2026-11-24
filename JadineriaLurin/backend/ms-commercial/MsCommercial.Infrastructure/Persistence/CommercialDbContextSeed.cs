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

    /// <summary>Registra las series SUNAT B001 (boleta) y F001 (factura) si no existen.</summary>
    public static async Task SeedAsync(CommercialDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var series = new[] { TipoComprobanteExtensions.SerieBoleta, TipoComprobanteExtensions.SerieFactura };

        foreach (var serie in series)
        {
            var exists = await dbContext.SerieCorrelativos
                .AnyAsync(item => item.Serie == serie, cancellationToken);

            if (exists)
                continue;

            await dbContext.SerieCorrelativos.AddAsync(SerieCorrelativo.Crear(serie), cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await SeedDemoSalesAsync(dbContext, cancellationToken);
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

        var codigos = demos.Select(sale => sale.Codigo).ToList();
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
