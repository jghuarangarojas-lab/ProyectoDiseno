using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Exceptions;
using MsCommercial.Application.Services;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using MsCommercial.Tests.Fakes;
using Xunit;

namespace MsCommercial.Tests;

/// <summary>
/// Pruebas de resiliencia del POS sin PostgreSQL: repositorios y clientes son
/// fakes en memoria, con la misma interfaz que usan los adaptadores HTTP/EF.
/// </summary>
public sealed class SaleServiceResilienceTests
{
    private static readonly Guid CajeroId = Guid.NewGuid();
    private static readonly Guid ProductoId = Guid.NewGuid();

    [Fact]
    public async Task Misma_clave_de_idempotencia_descuenta_stock_una_sola_vez_y_devuelve_el_mismo_comprobante()
    {
        var harness = new Harness();
        const string key = "carrito-cliente-1";

        var primera = await harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key);
        var segunda = await harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key);

        Assert.Equal(primera.Id, segunda.Id);
        Assert.Equal(primera.CodigoVenta, segunda.CodigoVenta);
        Assert.StartsWith("ID-", primera.CodigoVenta);
        Assert.Equal(primera.Comprobante!.NumeroCompleto, segunda.Comprobante!.NumeroCompleto);
        Assert.Equal(1, primera.Comprobante!.NumeroCorrelativo);
        Assert.Equal(1, segunda.Comprobante!.NumeroCorrelativo);
        Assert.Equal(1, harness.Inventory.BatchDeductCount);
        Assert.Equal(1, harness.Comprobantes.CorrelativosConsumidos);
        Assert.Equal(1, harness.Ventas.Count);
        Assert.Equal(38m, harness.Inventory.Stock(ProductoId));
    }

    [Fact]
    public async Task Doble_clic_concurrente_con_la_misma_clave_crea_una_sola_venta()
    {
        var harness = new Harness();
        const string key = "carrito-doble-clic";

        var resultados = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key)));

        Assert.Single(resultados.Select(r => r.Id).Distinct());
        Assert.Equal(1, harness.Inventory.BatchDeductCount);
        Assert.Equal(1, harness.Comprobantes.CorrelativosConsumidos);
        var todas = await harness.Ventas.QueryAsync(new VentaQuery());
        Assert.Single(todas);
    }

    [Fact]
    public async Task Precio_manipulado_por_el_cliente_es_corregido_al_oficial()
    {
        var harness = new Harness();
        var venta = await harness.Service.CreateAsync(
            CajeroId,
            Harness.NuevaVenta(precioCliente: 1m));

        var item = Assert.Single(venta.Items);
        Assert.Equal(18m, item.PrecioUnitario);
        Assert.Equal(36m, venta.Total);
    }

    [Fact]
    public async Task Fallo_de_delivery_deja_la_venta_persistida_y_el_estado_pendiente_luego_se_reintenta()
    {
        var harness = new Harness();
        harness.Delivery.Falla = true;

        var venta = await harness.Service.CreateAsync(
            CajeroId,
            Harness.NuevaVenta(requiereEnvio: true),
            "carrito-con-envio");

        Assert.Equal("PendienteReintentoDelivery", venta.EstadoVenta);
        Assert.NotNull(venta.DeliveryError);
        Assert.Null(venta.DeliveryOrderId);
        Assert.Equal(1, harness.Ventas.Count);
        Assert.Equal(1, harness.Inventory.BatchDeductCount);
        Assert.Equal(0, harness.Inventory.ReleaseCount);

        var pendientes = await harness.Service.GetPendingDeliveriesAsync();
        Assert.Single(pendientes);
        Assert.Equal(venta.Id, pendientes[0].VentaId);

        harness.Delivery.Falla = false;
        var reintentada = await harness.Service.RetryPendingDeliveryAsync(venta.Id);

        Assert.Equal("Confirmada", reintentada.EstadoVenta);
        Assert.Equal(harness.Delivery.UltimoOrderId, reintentada.DeliveryOrderId);
        Assert.Null(reintentada.DeliveryError);
        Assert.Empty(await harness.Service.GetPendingDeliveriesAsync());
    }

    [Fact]
    public async Task Timeout_de_delivery_tambien_deja_la_venta_persistida_y_pendiente()
    {
        var harness = new Harness();
        harness.Delivery.LanzaTimeout = true;

        var venta = await harness.Service.CreateAsync(
            CajeroId,
            Harness.NuevaVenta(requiereEnvio: true));

        Assert.Equal("PendienteReintentoDelivery", venta.EstadoVenta);
        Assert.Equal(1, harness.Ventas.Count);
        Assert.Equal(0, harness.Inventory.ReleaseCount);
        Assert.Single(await harness.Service.GetPendingDeliveriesAsync());
    }

    [Fact]
    public async Task Sunat_lento_o_caido_deja_el_comprobante_en_contingencia_y_la_venta_se_registra()
    {
        var harness = new Harness();
        harness.Sunat.LanzaExcepcion = true;

        var venta = await harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta());

        Assert.Equal(EstadoSunat.EnContingencia.ToCode(), venta.Comprobante!.EstadoSunat);
        Assert.Equal("Confirmada", venta.EstadoVenta);
        Assert.Equal(1, harness.Ventas.Count);
        Assert.Equal(1, harness.Inventory.BatchDeductCount);
        Assert.Equal(0, harness.Inventory.ReleaseCount);
    }

    [Fact]
    public async Task Fallo_del_pdf_tras_aceptar_sunat_no_compensa_y_el_worker_lo_regenera()
    {
        var harness = new Harness();
        harness.ReceiptStorage = new FakeReceiptStorageQueFalla();
        harness.RecrearServicio();

        var venta = await harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta());

        // SUNAT ya aceptó: la venta se conserva con stock descontado y el PDF
        // queda pendiente de regeneración en lugar de provocar un rollback falso.
        Assert.Equal("Confirmada", venta.EstadoVenta);
        Assert.Equal(EstadoSunat.Aceptado.ToCode(), venta.Comprobante!.EstadoSunat);
        Assert.Equal(string.Empty, venta.Comprobante.PdfUrl);
        Assert.Equal(0, harness.Inventory.ReleaseCount);
        Assert.Equal(38m, harness.Inventory.Stock(ProductoId));
        Assert.Equal(1, harness.Ventas.Count);

        harness.ReceiptStorage = new FakeReceiptStorage();
        var facturas = new InvoiceService(
            harness.Comprobantes,
            harness.Ventas,
            harness.Sunat,
            new FakeReceiptPdfGenerator(),
            harness.ReceiptStorage,
            new FakeQrCodeGenerator(),
            NullLogger<InvoiceService>.Instance);

        Assert.Equal(1, await facturas.RetryPendingPdfAsync());
        Assert.False(string.IsNullOrWhiteSpace(
            (await harness.Comprobantes.GetByVentaIdAsync(venta.Id))!.PdfUrl));
    }

    [Fact]
    public async Task Sunat_rechaza_y_compensa_stock_sin_gastar_correlativo()
    {
        const string key = "carrito-rechazado-sunat";
        var harness = new Harness();
        harness.Sunat.Estado = EstadoSunat.Rechazado;

        await Assert.ThrowsAsync<IntegrationException>(() =>
            harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key));

        Assert.Equal(0, harness.Comprobantes.CorrelativosConsumidos);
        Assert.Equal(0, harness.Ventas.Count);
        Assert.Equal(1, harness.Inventory.ReleaseCount);
        Assert.Equal(1, harness.Sunat.Llamadas);

        var recibo = await harness.Outbox.GetByIdempotencyKeyAsync(key);
        Assert.NotNull(recibo);
        Assert.NotNull(recibo!.PayloadHash);
        Assert.Equal(EstadoVenta.Compensada, recibo.EstadoVenta);

        // El retry con la misma clave se rechaza: SUNAT pudo aceptar el primer envío.
        await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key));

        Assert.Equal(0, harness.Comprobantes.CorrelativosConsumidos);
        Assert.Equal(1, harness.Inventory.BatchDeductCount);
        Assert.Equal(1, harness.Sunat.Llamadas);
    }

    [Fact]
    public async Task Misma_clave_con_payload_distinto_devuelve_409()
    {
        const string key = "carrito-body-modificado";
        var harness = new Harness();

        await harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key);

        var modificado = Harness.NuevaVenta();
        modificado.Items[0].Cantidad = 3;

        await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            harness.Service.CreateAsync(CajeroId, modificado, key));

        Assert.Equal(1, harness.Ventas.Count);
        Assert.Equal(1, harness.Comprobantes.CorrelativosConsumidos);
        Assert.Equal(1, harness.Sunat.Llamadas);
        Assert.Equal(38m, harness.Inventory.Stock(ProductoId));
    }

    [Fact]
    public async Task Perdedor_de_carrera_no_gasta_correlativo_ni_descuenta_stock()
    {
        const string key = "carrito-carrera";
        var ganadorHarness = new Harness();
        var ganador = await ganadorHarness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key);
        var ventaGanadora = await ganadorHarness.Ventas.GetByIdAsync(ganador.Id);

        var perdedorHarness = new Harness();
        await perdedorHarness.Ventas.AddAsync(ventaGanadora!);
        perdedorHarness.Ventas.ConflictoUnicoEnSiguienteSave = true;

        var resultado = await perdedorHarness.Service.CreateAsync(CajeroId, Harness.NuevaVenta(), key);

        Assert.Equal(ganador.Id, resultado.Id);
        Assert.Equal(0, perdedorHarness.Comprobantes.CorrelativosConsumidos);
        Assert.Equal(0, perdedorHarness.Sunat.Llamadas);
        Assert.Equal(0, perdedorHarness.Inventory.BatchDeductCount);
        Assert.Equal(0, perdedorHarness.Inventory.ReleaseCount);
    }

    [Fact]
    public async Task Token_xmin_del_pos_llega_al_descuento_y_se_devuelve_en_la_venta()
    {
        var harness = new Harness();
        var venta = Harness.NuevaVenta();
        venta.ConcurrencyToken = "777";

        var resultado = await harness.Service.CreateAsync(CajeroId, venta);

        Assert.Equal("777", harness.Inventory.UltimoToken);
        Assert.Equal("777", resultado.ConcurrencyToken);
    }

    [Fact]
    public async Task Compensacion_devuelve_el_lote_exacto_descontado()
    {
        var harness = new Harness();
        harness.Sunat.Estado = EstadoSunat.Rechazado;

        await Assert.ThrowsAsync<IntegrationException>(() =>
            harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta()));

        Assert.Equal($"LOTE-{ProductoId:N}", harness.Inventory.UltimoLoteCompensado);
        Assert.Equal(40m, harness.Inventory.Stock(ProductoId));
    }

    [Fact]
    public async Task Contingencia_programa_backoff_y_el_worker_reenvia_con_el_mismo_xml()
    {
        var harness = new Harness();
        harness.Sunat.LanzaExcepcion = true;

        await harness.Service.CreateAsync(CajeroId, Harness.NuevaVenta());

        var comprobante = Assert.Single(harness.Comprobantes.Snapshot().ById.Values);
        Assert.Equal(1, comprobante.SunatRetryAttempts);
        Assert.NotNull(comprobante.NextSunatRetryAtUtc);
        Assert.True(comprobante.NextSunatRetryAtUtc > DateTime.UtcNow);

        // OSE vuelve: el worker reclama la ventana y reenvía el XML ya firmado.
        typeof(Comprobante)
            .GetProperty(nameof(Comprobante.NextSunatRetryAtUtc))!
            .SetValue(comprobante, DateTime.UtcNow.AddMinutes(-1));
        harness.Sunat.LanzaExcepcion = false;
        var facturas = new InvoiceService(
            harness.Comprobantes,
            harness.Ventas,
            harness.Sunat,
            new FakeReceiptPdfGenerator(),
            harness.ReceiptStorage,
            new FakeQrCodeGenerator(),
            NullLogger<InvoiceService>.Instance);

        Assert.Equal(1, await facturas.RetryPendingSunatAsync());
        Assert.Equal(EstadoSunat.Aceptado, comprobante.EstadoSunat);
        Assert.Null(comprobante.NextSunatRetryAtUtc);
        Assert.Equal("<Invoice />", comprobante.XmlContent);
    }

    private sealed class Harness
    {
        public Harness()
        {
            Ventas = new InMemoryVentaRepository();
            Comprobantes = new InMemoryComprobanteRepository();
            Cajas = new InMemoryCajaTurnoRepository(CajeroId);
            Inventory = new FakeInventoryClient((ProductoId, "V001", 40m));
            Delivery = new FakeDeliveryClient();
            Sunat = new FakeSunatBillingService();
            Locks = new InMemoryIdempotencyLocks();
            Outbox = new InMemoryPendingDeliveryOutbox();
            Transacciones = new FakeSaleTransactionFactory(Ventas, Comprobantes);
            RecrearServicio();
        }

        public InMemoryVentaRepository Ventas { get; }
        public InMemoryComprobanteRepository Comprobantes { get; }
        public InMemoryCajaTurnoRepository Cajas { get; }
        public FakeInventoryClient Inventory { get; }
        public FakeDeliveryClient Delivery { get; }
        public FakeSunatBillingService Sunat { get; }
        public InMemoryIdempotencyLocks Locks { get; }
        public InMemoryPendingDeliveryOutbox Outbox { get; }
        public FakeSaleTransactionFactory Transacciones { get; }
        public IReceiptStorage ReceiptStorage { get; set; } = new FakeReceiptStorage();
        public SaleService Service { get; private set; } = null!;

        public void RecrearServicio()
        {
            Service = new SaleService(
                Cajas,
                Ventas,
                Comprobantes,
                Inventory,
                Delivery,
                new FakeUblDocumentGenerator(),
                Sunat,
                new FakeReceiptPdfGenerator(),
                ReceiptStorage,
                new FakePriceProvider(18m, 14.5m),
                Locks,
                Outbox,
                Options.Create(new CommercialPricingOptions
                {
                    WholesaleMinimumQuantity = 10,
                    WholesaleDiscountPercent = 10m
                }),
                NullLogger<SaleService>.Instance,
                Transacciones);
        }

        public static CreateVentaPosDto NuevaVenta(decimal precioCliente = 18m, bool requiereEnvio = false) => new()
        {
            TipoVenta = "Minorista",
            TipoComprobante = "Boleta",
            MedioPago = "Efectivo",
            MontoRecibido = 200m,
            Cliente = new ClientePosDto { Nombre = "Cliente prueba" },
            RequiereEnvio = requiereEnvio,
            DatosEnvio = requiereEnvio
                ? new DatosEnvioDto
                {
                    ClienteTelefono = "987654321",
                    DireccionEntrega = "Av. Central 123",
                    Distrito = "Lurín",
                    PesoTotalKg = 1m,
                    VolumenTotalM3 = 1m
                }
                : null,
            Items = new List<ItemVentaPosDto>
            {
                new()
                {
                    ProductoId = ProductoId,
                    Sku = "V001",
                    ProductoNombre = "Violeta",
                    TipoItem = "PlantaLote",
                    Cantidad = 2,
                    PrecioUnitario = precioCliente
                }
            }
        };
    }

    private sealed class FakeQrCodeGenerator : IQrCodeGenerator
    {
        public byte[] Generate(string content) => new byte[] { 4, 5, 6 };
    }

    private sealed class FakeReceiptStorageQueFalla : IReceiptStorage
    {
        public Task<string> SaveAsync(Guid comprobanteId, byte[] content, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Disco de comprobantes no disponible (simulado).");

        public Task<byte[]?> ReadAsync(Guid comprobanteId, CancellationToken cancellationToken = default) =>
            Task.FromResult<byte[]?>(null);
    }
}
