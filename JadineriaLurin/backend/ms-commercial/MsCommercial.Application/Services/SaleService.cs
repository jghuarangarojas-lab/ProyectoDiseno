using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Exceptions;
using MsCommercial.Application.Interfaces;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Application.Mapping;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;
using MsCommercial.Domain.ValueObjects;

namespace MsCommercial.Application.Services;

public sealed class SaleService : ISaleService
{
    private const int MaxPageSize = 200;

    private readonly ICajaTurnoRepository _cajaRepository;
    private readonly IVentaRepository _ventaRepository;
    private readonly IComprobanteRepository _comprobanteRepository;
    private readonly IInventoryClient _inventoryClient;
    private readonly IDeliveryClient _deliveryClient;
    private readonly IUblDocumentGenerator _ublGenerator;
    private readonly ISunatBillingService _sunat;
    private readonly IReceiptPdfGenerator _pdfGenerator;
    private readonly IReceiptStorage _receiptStorage;
    private readonly CommercialPricingOptions _pricing;
    private readonly ILogger<SaleService> _logger;

    public SaleService(
        ICajaTurnoRepository cajaRepository,
        IVentaRepository ventaRepository,
        IComprobanteRepository comprobanteRepository,
        IInventoryClient inventoryClient,
        IDeliveryClient deliveryClient,
        IUblDocumentGenerator ublGenerator,
        ISunatBillingService sunat,
        IReceiptPdfGenerator pdfGenerator,
        IReceiptStorage receiptStorage,
        IOptions<CommercialPricingOptions> pricing,
        ILogger<SaleService> logger)
    {
        _cajaRepository = cajaRepository;
        _ventaRepository = ventaRepository;
        _comprobanteRepository = comprobanteRepository;
        _inventoryClient = inventoryClient;
        _deliveryClient = deliveryClient;
        _ublGenerator = ublGenerator;
        _sunat = sunat;
        _pdfGenerator = pdfGenerator;
        _receiptStorage = receiptStorage;
        _pricing = pricing.Value;
        _logger = logger;
    }

    public async Task<VentaDetailDto> CreateAsync(
        Guid cajeroId,
        CreateVentaPosDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (cajeroId == Guid.Empty)
            throw new CommercialDomainException("No se pudo identificar al cajero autenticado.");

        if (request.Items is null || request.Items.Count == 0)
            throw new CommercialDomainException("La venta debe contener al menos un item.");

        var tipoVenta = TipoVentaExtensions.FromCode(request.TipoVenta);
        var tipoComprobante = TipoComprobanteExtensions.FromCode(request.TipoComprobante);
        var medioPago = MedioPagoExtensions.FromCode(request.MedioPago);

        ValidarDatosEnvio(request);

        var caja = await _cajaRepository.GetOpenByCajeroAsync(cajeroId, cancellationToken)
            ?? throw new CajaNoAbiertaException(cajeroId);

        var cliente = request.Cliente ?? new ClientePosDto();
        var tipoDoc = ClienteTipoDocExtensions.FromCode(cliente.TipoDoc);

        var items = request.Items
            .Select(item => new ItemVentaInput(
                item.ProductoId,
                item.Sku,
                item.ProductoNombre,
                TipoItemExtensions.FromCode(item.TipoItem),
                item.Cantidad,
                item.PrecioUnitario))
            .ToList();

        var venta = Venta.Crear(
            codigoVenta: BuildCodigoVenta(),
            cajaTurnoId: caja.Id,
            cajeroId: cajeroId,
            clienteId: cliente.ClienteId,
            clienteNombre: cliente.Nombre ?? "Cliente varios",
            clienteTipoDoc: tipoDoc,
            clienteNumeroDoc: cliente.NumeroDoc,
            tipoVenta: tipoVenta,
            medioPago: medioPago,
            montoRecibido: request.MontoRecibido,
            requiereEnvio: request.RequiereEnvio,
            items: items,
            politicaMayorista: new DescuentoMayorista(
                _pricing.WholesaleMinimumQuantity,
                _pricing.WholesaleDiscountPercent));

        // La validación SUNAT (serie RUC/DNI) ocurre antes de tocar el stock.
        var serie = tipoComprobante.SerieFor();
        var numeroCorrelativo = await _comprobanteRepository.GetNextCorrelativoAsync(serie, cancellationToken);
        var comprobante = Comprobante.Crear(venta.Id, tipoComprobante, serie, numeroCorrelativo, venta);

        await ValidarYDescontarStockAsync(items, venta.CodigoVenta, cancellationToken);

        var ubl = _ublGenerator.Generate(venta, comprobante);
        comprobante.RegistrarXml(ubl.Xml, ubl.DigestValue, ubl.QrData);

        var sunatResult = await EnviarSunatAsync(comprobante, venta, cancellationToken);
        AplicarResultadoSunat(comprobante, sunatResult);

        var pdf = _pdfGenerator.Generate(venta, comprobante);
        var pdfUrl = await _receiptStorage.SaveAsync(comprobante.Id, pdf, cancellationToken);
        comprobante.RegistrarPdf(pdfUrl);

        caja.RegistrarVenta(medioPago, venta.Total);

        await _ventaRepository.AddAsync(venta, cancellationToken);
        await _comprobanteRepository.AddAsync(comprobante, cancellationToken);
        await _ventaRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Venta {CodigoVenta} registrada por cajero {CajeroId}: total {Total}, comprobante {Comprobante}, SUNAT {Estado}.",
            venta.CodigoVenta, cajeroId, venta.Total, comprobante.NumeroCompleto, comprobante.EstadoSunat.ToCode());

        var (deliveryOrderId, deliveryError) = await CrearOrdenEntregaAsync(request, venta, cancellationToken);

        return CommercialMappings.MapVenta(venta, comprobante, deliveryOrderId, deliveryError);
    }

    public async Task<IReadOnlyList<VentaSummaryDto>> QueryAsync(
        VentaQuery query,
        CancellationToken cancellationToken = default)
    {
        query ??= new VentaQuery();

        if (query.Page < 1)
            query.Page = 1;

        if (query.PageSize is < 1 or > MaxPageSize)
            query.PageSize = 50;

        // Valida los códigos recibidos antes de consultar.
        if (!string.IsNullOrWhiteSpace(query.TipoComprobante))
            TipoComprobanteExtensions.FromCode(query.TipoComprobante);

        if (!string.IsNullOrWhiteSpace(query.EstadoSunat))
            EstadoSunatExtensions.FromCode(query.EstadoSunat);

        var ventas = await _ventaRepository.QueryAsync(query, cancellationToken);
        return ventas.Select(CommercialMappings.MapSummary).ToList();
    }

    public async Task<VentaDetailDto> GetAsync(Guid ventaId, CancellationToken cancellationToken = default)
    {
        var venta = await _ventaRepository.GetByIdAsync(ventaId, cancellationToken)
            ?? throw new VentaNotFoundException(ventaId);

        return CommercialMappings.MapVenta(venta, venta.Comprobante);
    }

    private async Task ValidarYDescontarStockAsync(
        IReadOnlyList<ItemVentaInput> items,
        string codigoVenta,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<InventoryProduct> catalogo;
        try
        {
            catalogo = await _inventoryClient.GetProductsAsync(cancellationToken);
        }
        catch (IntegrationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new IntegrationException(
                "No se pudo consultar el catálogo de ms-inventory para validar stock.", ex);
        }

        var porId = catalogo.ToDictionary(p => p.Id);

        foreach (var item in items)
        {
            if (!porId.TryGetValue(item.ProductoId, out var producto))
                throw new IntegrationException(
                    $"El producto '{item.ProductoNombre}' ({item.Sku}) no existe en el inventario.");

            if (producto.StockDisponible < item.Cantidad)
                throw new IntegrationException(
                    $"Stock insuficiente para '{item.ProductoNombre}' ({item.Sku}): solicitado {item.Cantidad}, disponible {producto.StockDisponible}.");
        }

        foreach (var item in items)
        {
            await _inventoryClient.DeductStockAsync(
                item.ProductoId,
                item.Cantidad,
                $"Venta {codigoVenta}",
                cancellationToken);
        }
    }

    private async Task<SunatSendResult> EnviarSunatAsync(
        Comprobante comprobante,
        Venta venta,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _sunat.SendAsync(comprobante, venta, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error enviando {Comprobante} a SUNAT; se marca en contingencia.", comprobante.NumeroCompleto);
            return new SunatSendResult(
                EstadoSunat.EnContingencia,
                "SUNAT no respondió. El comprobante quedó emitido en contingencia para reenvío manual.",
                true);
        }
    }

    private static void AplicarResultadoSunat(Comprobante comprobante, SunatSendResult result)
    {
        switch (result.Estado)
        {
            case EstadoSunat.Aceptado:
                comprobante.MarcarAceptado(result.CdrResponse);
                break;

            case EstadoSunat.Rechazado:
                comprobante.MarcarRechazado(result.CdrResponse);
                break;

            default:
                comprobante.MarcarContingencia(result.CdrResponse);
                break;
        }
    }

    private async Task<(Guid? OrderId, string? Error)> CrearOrdenEntregaAsync(
        CreateVentaPosDto request,
        Venta venta,
        CancellationToken cancellationToken)
    {
        if (!request.RequiereEnvio || request.DatosEnvio is null)
            return (null, null);

        var datos = request.DatosEnvio;
        var address = string.IsNullOrWhiteSpace(datos.Distrito)
            ? datos.DireccionEntrega!.Trim()
            : $"{datos.DireccionEntrega!.Trim()}, {datos.Distrito.Trim()}";

        var reference = string.Join(" | ", new[]
        {
            datos.ReferenciaUbicacion,
            datos.NotasEspeciales
        }.Where(value => !string.IsNullOrWhiteSpace(value)));

        try
        {
            var orderId = await _deliveryClient.CreateFromSaleAsync(
                new DeliveryFromSaleRequest(
                    venta.Id,
                    datos.ClienteTelefono!.Trim(),
                    address,
                    datos.Distrito!.Trim(),
                    string.IsNullOrWhiteSpace(reference) ? null : reference,
                    datos.NotasEspeciales,
                    datos.PesoTotalKg,
                    datos.VolumenTotalM3),
                cancellationToken);

            return (orderId, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex,
                "La venta {CodigoVenta} se registró, pero no se pudo crear la orden de delivery.",
                venta.CodigoVenta);

            return (null, "La venta se registró, pero no se pudo crear la orden de delivery. Reintente desde logística.");
        }
    }

    private static void ValidarDatosEnvio(CreateVentaPosDto request)
    {
        if (!request.RequiereEnvio)
            return;

        var datos = request.DatosEnvio
            ?? throw new CommercialDomainException("La venta requiere envío, pero no se enviaron los datos de entrega.");

        if (string.IsNullOrWhiteSpace(datos.DireccionEntrega))
            throw new CommercialDomainException("La dirección de entrega es obligatoria cuando la venta requiere envío.");

        if (string.IsNullOrWhiteSpace(datos.Distrito))
            throw new CommercialDomainException("El distrito de entrega es obligatorio cuando la venta requiere envío.");

        if (string.IsNullOrWhiteSpace(datos.ClienteTelefono))
            throw new CommercialDomainException("El teléfono de contacto es obligatorio cuando la venta requiere envío.");
    }

    private static string BuildCodigoVenta() =>
        $"VTA-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..22].ToUpperInvariant();
}
