using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
    private readonly IProductPriceProvider _priceProvider;
    private readonly IIdempotencyLocks _idempotencyLocks;
    private readonly IPendingDeliveryOutbox _outbox;
    private readonly ISaleTransactionFactory _transactionFactory;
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
        IProductPriceProvider priceProvider,
        IIdempotencyLocks idempotencyLocks,
        IPendingDeliveryOutbox outbox,
        IOptions<CommercialPricingOptions> pricing,
        ILogger<SaleService> logger,
        ISaleTransactionFactory? transactionFactory = null)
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
        _priceProvider = priceProvider;
        _idempotencyLocks = idempotencyLocks;
        _outbox = outbox;
        _transactionFactory = transactionFactory ?? new NoOpSaleTransactionFactory();
        _pricing = pricing.Value;
        _logger = logger;
    }

    public async Task<VentaDetailDto> CreateAsync(
        Guid cajeroId,
        CreateVentaPosDto request,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (cajeroId == Guid.Empty)
            throw new CommercialDomainException("No se pudo identificar al cajero autenticado.");

        if (request.Items is null || request.Items.Count == 0)
            throw new CommercialDomainException("La venta debe contener al menos un item.");

        var key = NormalizarIdempotencyKey(idempotencyKey);
        // Reutilizamos el índice único ya existente commercial.sales.sale_code.
        // No se crea ninguna tabla/columna nueva para idempotencia.
        var codigoVenta = key is null ? BuildCodigoVenta() : BuildCodigoVenta(key);
        var payloadHash = CalcularHashPayload(request);

        if (key is not null)
        {
            await ValidarReciboAsync(key, payloadHash, cancellationToken);

            var existente = await _ventaRepository.GetByCodigoAsync(codigoVenta, cancellationToken);
            if (existente is not null)
                return await MapExistingAsync(existente, key, payloadHash, cancellationToken);
        }

        // El doble clic concurrente dentro del mismo proceso se serializa por clave.
        // El índice único de sale_code protege además el caso multi-proceso.
        var gate = key is null ? null : _idempotencyLocks.Get(key);
        if (gate is not null)
            await gate.WaitAsync(cancellationToken);

        try
        {
            if (key is not null)
            {
                await ValidarReciboAsync(key, payloadHash, cancellationToken);

                var recheck = await _ventaRepository.GetByCodigoAsync(codigoVenta, cancellationToken);
                if (recheck is not null)
                    return await MapExistingAsync(recheck, key, payloadHash, cancellationToken);
            }

            return await EjecutarVentaAsync(
                cajeroId, request, key, codigoVenta, payloadHash, cancellationToken);
        }
        finally
        {
            gate?.Release();
        }
    }

    /// <summary>
    /// El outbox sirve además de recibo de la clave. Sin él, un retry tras un
    /// fallo antes del commit volvería a pedir correlativo y a llamar a SUNAT.
    /// </summary>
    private async Task ValidarReciboAsync(
        string key,
        string payloadHash,
        CancellationToken cancellationToken)
    {
        var recibo = await _outbox.GetByIdempotencyKeyAsync(key, cancellationToken);
        if (recibo is null)
            return;

        if (recibo.PayloadHash is not null &&
            !string.Equals(recibo.PayloadHash, payloadHash, StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException(
                "La clave de idempotencia ya se usó con un payload distinto. Use una nueva clave.");
        }

        if (recibo.EstadoVenta is EstadoVenta.Compensada or EstadoVenta.Fallida)
        {
            throw new IdempotencyConflictException(
                "La clave de idempotencia ya se usó en una operación compensada. Use una nueva clave.");
        }
    }

    private async Task<VentaDetailDto> EjecutarVentaAsync(
        Guid cajeroId,
        CreateVentaPosDto request,
        string? key,
        string codigoVenta,
        string payloadHash,
        CancellationToken cancellationToken)
    {
        var tipoVenta = TipoVentaExtensions.FromCode(request.TipoVenta);
        var tipoComprobante = TipoComprobanteExtensions.FromCode(request.TipoComprobante);
        var medioPago = MedioPagoExtensions.FromCode(request.MedioPago);

        ValidarDatosEnvio(request);

        var caja = await _cajaRepository.GetOpenByCajeroAsync(cajeroId, cancellationToken)
            ?? throw new CajaNoAbiertaException(cajeroId);

        var cliente = request.Cliente ?? new ClientePosDto();
        var tipoDoc = ClienteTipoDocExtensions.FromCode(cliente.TipoDoc);

        var catalogo = await ObtenerCatalogoAsync(cancellationToken);
        var porId = catalogo.ToDictionary(producto => producto.Id);

        // El precio enviado por el POS es sólo informativo: se recalcula con la
        // fuente oficial. Se conservan las reglas de descuento del dominio.
        var items = new List<ItemVentaInput>(request.Items.Count);
        foreach (var item in request.Items)
        {
            if (!porId.TryGetValue(item.ProductoId, out var producto))
                throw new IntegrationException(
                    $"El producto '{item.ProductoNombre}' ({item.Sku}) no existe en el inventario.");

            if (!string.Equals(item.Sku, producto.Sku, StringComparison.OrdinalIgnoreCase))
                throw new IntegrationException(
                    $"El código SKU '{item.Sku}' no corresponde al producto '{producto.Nombre}'.");

            var precioOficial = ResolverPrecioOficial(item, producto, tipoVenta);
            if (item.PrecioUnitario != precioOficial)
                _logger.LogWarning(
                    "El POS envió precio {PrecioCliente} para el SKU {Sku}; se usa el oficial {PrecioOficial}.",
                    item.PrecioUnitario, item.Sku, precioOficial);

            items.Add(new ItemVentaInput(
                item.ProductoId,
                item.Sku,
                item.ProductoNombre,
                TipoItemExtensions.FromCode(item.TipoItem),
                item.Cantidad,
                precioOficial));
        }

        var venta = Venta.Crear(
            codigoVenta: codigoVenta,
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
                _pricing.WholesaleDiscountPercent),
            // Id estable por clave: también ayuda a ms-inventory a deduplicar el lote.
            id: key is null ? null : IdDeterminista(key));

        var serie = tipoComprobante.SerieFor();
        IReadOnlyList<InventoryStockLineResult> lineasStock = [];
        string? concurrencyToken = null;
        Comprobante? comprobante = null;

        // Claim temprano: el índice único de sale_code decide la carrera ANTES
        // de reservar correlativo, descontar stock o llamar a SUNAT. Todo ocurre
        // en la misma transacción, así que el rollback del perdedor devuelve
        // también el último número de la serie.
        await using var tx = _transactionFactory.Create();
        await tx.BeginAsync(cancellationToken);
        await _ventaRepository.AddAsync(venta, cancellationToken);

        try
        {
            await _ventaRepository.SaveChangesAsync(cancellationToken);

            // La validación SUNAT (serie RUC/DNI) ocurre antes de tocar el stock.
            var numeroCorrelativo = await _comprobanteRepository.GetNextCorrelativoAsync(serie, cancellationToken);
            comprobante = Comprobante.Crear(venta.Id, tipoComprobante, serie, numeroCorrelativo, venta);

            lineasStock = await DescontarStockAsync(
                venta.Id,
                items,
                porId,
                codigoVenta,
                request.ConcurrencyToken,
                cancellationToken);
            concurrencyToken = lineasStock
                .FirstOrDefault(linea => !string.IsNullOrWhiteSpace(linea.ConcurrencyToken))
                ?.ConcurrencyToken;

            var ubl = _ublGenerator.Generate(venta, comprobante);
            comprobante.RegistrarXml(ubl.Xml, ubl.DigestValue, ubl.QrData);

            var sunatResult = await EnviarSunatAsync(comprobante, venta, cancellationToken);

            // Saga: un rechazo explícito de SUNAT no es contingencia. Se aborta
            // la transacción (incluido el correlativo) y se compensa el stock.
            if (sunatResult.Estado == EstadoSunat.Rechazado)
                throw new IntegrationException(
                    $"SUNAT rechazó el comprobante {comprobante.NumeroCompleto}: {sunatResult.CdrResponse}");

            AplicarResultadoSunat(comprobante, sunatResult);

            try
            {
                var pdf = _pdfGenerator.Generate(venta, comprobante);
                var pdfUrl = await _receiptStorage.SaveAsync(comprobante.Id, pdf, cancellationToken);
                comprobante.RegistrarPdf(pdfUrl);
            }
            catch (Exception ex) when (!EsCancelacionDelLlamador(ex, cancellationToken))
            {
                // SUNAT ya aceptó el comprobante: rollback sería peor (documento
                // aceptado sin venta). Se confirma la venta con pdf_url vacío y
                // el worker SunatRetryWorker regenera el PDF; GetPdf también lo hace.
                _logger.LogCritical(ex,
                    "SUNAT aceptó {Comprobante} pero no se pudo guardar el PDF. Se registra para regeneración.",
                    comprobante.NumeroCompleto);
            }

            caja.RegistrarVenta(medioPago, venta.Total);

            await _comprobanteRepository.AddAsync(comprobante, cancellationToken);
            await _ventaRepository.SaveChangesAsync(cancellationToken);

            // El recibo de idempotencia se escribe ANTES del commit, con la misma
            // transacción: no puede quedar una venta confirmada sin su clave única.
            await GuardarReciboAsync(venta.Id, key, payloadHash, cancellationToken);

            await tx.CommitAsync(cancellationToken);

            // A partir de aquí la venta es responsable del stock: un fallo de
            // delivery se resuelve con el outbox, no con una compensación.
            lineasStock = [];
        }
        catch (Exception ex) when (!EsCancelacionDelLlamador(ex, cancellationToken))
        {
            await tx.RollbackAsync(CancellationToken.None);

            if (EsConflictoUnico(ex))
            {
                var ganador = await _ventaRepository.GetByCodigoAsync(codigoVenta, CancellationToken.None);
                if (ganador is not null)
                {
                    // Perdió la carrera por el índice único: no descontó stock
                    // (el claim falló primero) y devuelve la venta ganadora.
                    if (lineasStock.Count > 0)
                        await CompensarStockAsync(venta.Id, lineasStock, key, payloadHash, CancellationToken.None);

                    return await MapExistingAsync(ganador, key, payloadHash, CancellationToken.None);
                }
            }

            if (lineasStock.Count > 0)
                await CompensarStockAsync(venta.Id, lineasStock, key, payloadHash, CancellationToken.None);

            throw;
        }

        _logger.LogInformation(
            "Venta {CodigoVenta} registrada por cajero {CajeroId}: total {Total}, comprobante {Comprobante}, SUNAT {Estado}.",
            venta.CodigoVenta, cajeroId, venta.Total, comprobante!.NumeroCompleto, comprobante.EstadoSunat.ToCode());

        var deliveryRequest = BuildDeliveryRequest(request, venta);
        if (deliveryRequest is null)
            return CommercialMappings.MapVenta(venta, comprobante!, concurrencyToken: concurrencyToken);

        var (orderId, deliveryError) = await CrearOrdenEntregaAsync(deliveryRequest, venta, cancellationToken);
        if (deliveryError is null)
            return CommercialMappings.MapVenta(venta, comprobante!, orderId, concurrencyToken: concurrencyToken);

        await GuardarPendienteAsync(
            venta.Id,
            key,
            payloadHash,
            deliveryRequest,
            deliveryError,
            attempts: 1,
            cancellationToken);

        return CommercialMappings.MapVenta(
            venta,
            comprobante!,
            orderId,
            deliveryError,
            EstadoVenta.PendienteReintentoDelivery.ToCode(),
            deliveryRetryAttempts: 1,
            concurrencyToken: concurrencyToken);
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

        return await MapExistingAsync(venta, null, null, cancellationToken);
    }

    public async Task<IReadOnlyList<PendingDeliveryDto>> GetPendingDeliveriesAsync(
        CancellationToken cancellationToken = default)
    {
        var registros = await _outbox.ListAsync(cancellationToken);
        var pendientes = new List<PendingDeliveryDto>();

        foreach (var registro in registros.Where(r => r.EstadoVenta == EstadoVenta.PendienteReintentoDelivery))
        {
            var venta = await _ventaRepository.GetByIdAsync(registro.VentaId, cancellationToken);
            pendientes.Add(new PendingDeliveryDto(
                registro.VentaId,
                venta?.CodigoVenta ?? string.Empty,
                EstadoVentaExtensions.ToCode(registro.EstadoVenta),
                registro.DeliveryError,
                registro.Attempts,
                registro.NextAttemptAtUtc));
        }

        return pendientes;
    }

    public async Task<VentaDetailDto> RetryPendingDeliveryAsync(
        Guid ventaId,
        CancellationToken cancellationToken = default)
    {
        var venta = await _ventaRepository.GetByIdAsync(ventaId, cancellationToken)
            ?? throw new VentaNotFoundException(ventaId);

        var comprobante = await _comprobanteRepository.GetByVentaIdAsync(ventaId, cancellationToken);
        var registro = await _outbox.GetByVentaIdAsync(ventaId, cancellationToken);

        if (registro is null
            || registro.EstadoVenta != EstadoVenta.PendienteReintentoDelivery
            || registro.DeliveryRequest is null)
        {
            return CommercialMappings.MapVenta(
                venta,
                comprobante,
                registro?.DeliveryOrderId,
                registro?.DeliveryError,
                registro?.EstadoVenta.ToCode() ?? EstadoVenta.Confirmada.ToCode(),
                registro?.Attempts ?? 0);
        }

        try
        {
            var orderId = await _deliveryClient.CreateFromSaleAsync(registro.DeliveryRequest, cancellationToken)
                ?? throw new IntegrationException("ms-delivery no devolvió el id de la orden de entrega.");

            registro.Attempts++;
            registro.EstadoVenta = EstadoVenta.Confirmada;
            registro.DeliveryOrderId = orderId;
            registro.DeliveryError = null;
            registro.UpdatedAtUtc = DateTime.UtcNow;
            await _outbox.SaveAsync(registro, cancellationToken);

            return CommercialMappings.MapVenta(
                venta,
                comprobante,
                orderId,
                null,
                EstadoVenta.Confirmada.ToCode(),
                registro.Attempts);
        }
        catch (Exception ex) when (!EsCancelacionDelLlamador(ex, cancellationToken))
        {
            _logger.LogWarning(ex, "Reintento de delivery falló para la venta {VentaId}.", ventaId);

            registro.Attempts++;
            registro.DeliveryError = ex.Message;
            registro.NextAttemptAtUtc = CalcularSiguienteIntento(registro.Attempts);
            registro.UpdatedAtUtc = DateTime.UtcNow;
            await _outbox.SaveAsync(registro, cancellationToken);

            return CommercialMappings.MapVenta(
                venta,
                comprobante,
                null,
                registro.DeliveryError,
                EstadoVenta.PendienteReintentoDelivery.ToCode(),
                registro.Attempts);
        }
    }

    private async Task<VentaDetailDto> MapExistingAsync(
        Venta venta,
        string? key,
        string? payloadHash,
        CancellationToken cancellationToken)
    {
        var comprobante = await _comprobanteRepository.GetByVentaIdAsync(venta.Id, cancellationToken);
        var registro = key is not null
            ? await _outbox.GetByIdempotencyKeyAsync(key, cancellationToken)
            : await _outbox.GetByVentaIdAsync(venta.Id, cancellationToken);

        if (key is not null && payloadHash is not null && registro?.PayloadHash is not null &&
            !string.Equals(registro.PayloadHash, payloadHash, StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException(
                "La clave de idempotencia ya se usó con un payload distinto. Use una nueva clave.");
        }

        return CommercialMappings.MapVenta(
            venta,
            comprobante,
            registro?.DeliveryOrderId,
            registro?.DeliveryError,
            registro?.EstadoVenta.ToCode() ?? EstadoVenta.Confirmada.ToCode(),
            registro?.Attempts ?? 0);
    }

    private async Task<IReadOnlyList<InventoryProduct>> ObtenerCatalogoAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _inventoryClient.GetProductsAsync(cancellationToken);
        }
        catch (IntegrationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new IntegrationException(
                "No se pudo consultar el catálogo de ms-inventory para validar stock y precios.", ex);
        }
    }

    private decimal ResolverPrecioOficial(ItemVentaPosDto item, InventoryProduct producto, TipoVenta tipoVenta)
    {
        ProductPrice precio;
        try
        {
            precio = _priceProvider.Get(item.Sku, producto.Categoria);
        }
        catch (Exception ex)
        {
            throw new IntegrationException(
                $"No se pudo obtener el precio oficial del SKU '{item.Sku}'.", ex);
        }

        var oficial = tipoVenta == TipoVenta.Mayorista ? precio.Mayorista : precio.Minorista;
        if (oficial <= 0m)
            throw new IntegrationException(
                $"No hay precio oficial configurado para el SKU '{item.Sku}'.");

        return oficial;
    }

    private async Task<IReadOnlyList<InventoryStockLineResult>> DescontarStockAsync(
        Guid ventaId,
        IReadOnlyList<ItemVentaInput> items,
        IReadOnlyDictionary<Guid, InventoryProduct> porId,
        string codigoVenta,
        string? concurrencyToken,
        CancellationToken cancellationToken)
    {
        // Validación previa: evita exponer stock y descuentos parciales.
        var cantidadesPorProducto = items
            .GroupBy(item => item.ProductoId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Cantidad));

        foreach (var (productoId, cantidadTotal) in cantidadesPorProducto)
        {
            var producto = porId[productoId];
            if (producto.StockDisponible < cantidadTotal)
                throw new IntegrationException(
                    $"Stock insuficiente para '{producto.Nombre}' ({producto.Sku}): solicitado {cantidadTotal}, disponible {producto.StockDisponible}.");
        }

        var lineas = new List<InventoryStockLineResult>();

        // Plantas/especies: lote FEFO transaccional del endpoint batch. El
        // token xmin que llega del POS se valida dentro del UPDATE condicional;
        // nunca se usa la clave de idempotencia como token (no es numérica).
        var especies = items
            .Where(item => item.TipoItem != TipoItem.Insumo)
            .GroupBy(item => item.ProductoId)
            .Select(group => new InventoryStockItem(
                group.Key,
                "Especie",
                group.Sum(item => item.Cantidad)))
            .ToList();

        if (especies.Count > 0)
            lineas.AddRange(await _inventoryClient.DeductStockBatchAsync(
                ventaId,
                especies,
                concurrencyToken,
                cancellationToken));

        // Insumos: se conserva el contrato legacy por producto. La línea
        // devuelta permite compensar exactamente el mismo grupo y cantidad.
        foreach (var (productoId, cantidadTotal) in cantidadesPorProducto)
        {
            if (items.All(item => item.ProductoId != productoId || item.TipoItem != TipoItem.Insumo))
                continue;

            await _inventoryClient.DeductStockAsync(
                productoId,
                (int)cantidadTotal,
                $"Venta {codigoVenta}",
                cancellationToken);

            lineas.Add(new InventoryStockLineResult(
                productoId,
                "Insumo",
                cantidadTotal,
                null,
                null));
        }

        return lineas;
    }

    private async Task CompensarStockAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockLineResult> lineas,
        string? key,
        string payloadHash,
        CancellationToken cancellationToken)
    {
        var estado = EstadoVenta.Compensada;
        try
        {
            // Se devuelve el lote exacto que se descontó (incluye lotes que
            // quedaron Agotado) y se agrupa por producto para no compensar dos
            // veces la misma línea.
            var items = lineas
                .GroupBy(linea => (linea.ProductoId, linea.TipoItem, linea.CodigoLote))
                .Select(group => new InventoryStockItem(
                    group.Key.ProductoId,
                    group.Key.TipoItem,
                    group.Sum(linea => linea.Cantidad),
                    group.Key.CodigoLote))
                .ToList();

            await _inventoryClient.ReleaseStockAsync(ventaId, items, cancellationToken);
        }
        catch (Exception ex)
        {
            estado = EstadoVenta.Fallida;
            _logger.LogCritical(ex,
                "No se pudo compensar el stock de la venta no persistida {VentaId}. Revisión manual necesaria.",
                ventaId);
        }

        try
        {
            await _outbox.SaveAsync(new PendingDeliveryRecord
            {
                VentaId = ventaId,
                IdempotencyKey = key,
                PayloadHash = payloadHash,
                EstadoVenta = estado,
                DeliveryError = "Venta no persistida: operación compensada.",
                Attempts = 0,
                NextAttemptAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo registrar la compensación de {VentaId} en el outbox.", ventaId);
        }
    }

    /// <summary>
    /// Con clave se conserva un recibo Confirmada con el hash del payload: es lo
    /// que impide que un retry reenvíe el comprobante a SUNAT. Sin clave se
    /// mantiene el comportamiento anterior de limpiar el outbox.
    /// </summary>
    private async Task GuardarReciboAsync(
        Guid ventaId,
        string? key,
        string payloadHash,
        CancellationToken cancellationToken)
    {
        try
        {
            if (key is null)
            {
                await _outbox.RemoveAsync(ventaId, cancellationToken);
                return;
            }

            await _outbox.SaveAsync(new PendingDeliveryRecord
            {
                VentaId = ventaId,
                IdempotencyKey = key,
                PayloadHash = payloadHash,
                EstadoVenta = EstadoVenta.Confirmada,
                Attempts = 0,
                NextAttemptAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo actualizar el recibo de la venta {VentaId}.", ventaId);
        }
    }

    private async Task GuardarPendienteAsync(
        Guid ventaId,
        string? key,
        string payloadHash,
        DeliveryFromSaleRequest deliveryRequest,
        string error,
        int attempts,
        CancellationToken cancellationToken)
    {
        try
        {
            await _outbox.SaveAsync(new PendingDeliveryRecord
            {
                VentaId = ventaId,
                IdempotencyKey = key,
                PayloadHash = payloadHash,
                EstadoVenta = EstadoVenta.PendienteReintentoDelivery,
                DeliveryRequest = deliveryRequest,
                DeliveryError = error,
                Attempts = attempts,
                NextAttemptAtUtc = CalcularSiguienteIntento(attempts),
                UpdatedAtUtc = DateTime.UtcNow
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            // La venta ya se persistió: nunca debemos responder 5xx por un fallo
            // del outbox. El worker seguirá intentando desde el propio servicio.
            _logger.LogCritical(ex,
                "La venta {VentaId} quedó con delivery pendiente pero el outbox no pudo escribirse.",
                ventaId);
        }
    }

    private static DateTime CalcularSiguienteIntento(int attempts)
    {
        var segundos = Math.Min(300, 30 * Math.Pow(2, Math.Max(0, attempts - 1)));
        return DateTime.UtcNow.AddSeconds(segundos);
    }

    private static DeliveryFromSaleRequest? BuildDeliveryRequest(CreateVentaPosDto request, Venta venta)
    {
        if (!request.RequiereEnvio || request.DatosEnvio is null)
            return null;

        var datos = request.DatosEnvio;
        var address = string.IsNullOrWhiteSpace(datos.Distrito)
            ? datos.DireccionEntrega!.Trim()
            : $"{datos.DireccionEntrega!.Trim()}, {datos.Distrito.Trim()}";

        var reference = string.Join(" | ", new[]
        {
            datos.ReferenciaUbicacion,
            datos.NotasEspeciales
        }.Where(value => !string.IsNullOrWhiteSpace(value)));

        return new DeliveryFromSaleRequest(
            venta.Id,
            datos.ClienteTelefono!.Trim(),
            address,
            datos.Distrito!.Trim(),
            string.IsNullOrWhiteSpace(reference) ? null : reference,
            datos.NotasEspeciales,
            datos.PesoTotalKg,
            datos.VolumenTotalM3);
    }

    private async Task<(Guid? OrderId, string? Error)> CrearOrdenEntregaAsync(
        DeliveryFromSaleRequest deliveryRequest,
        Venta venta,
        CancellationToken cancellationToken)
    {
        try
        {
            var orderId = await _deliveryClient.CreateFromSaleAsync(deliveryRequest, cancellationToken);
            if (orderId is null)
                throw new IntegrationException("ms-delivery no devolvió el id de la orden de entrega.");

            return (orderId, null);
        }
        catch (Exception ex) when (!EsCancelacionDelLlamador(ex, cancellationToken))
        {
            _logger.LogWarning(ex,
                "La venta {CodigoVenta} se registró, pero no se pudo crear la orden de delivery.",
                venta.CodigoVenta);

            return (null, "La venta se registró, pero no se pudo crear la orden de delivery. Reintente desde logística.");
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
        catch (Exception ex) when (!EsCancelacionDelLlamador(ex, cancellationToken))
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

    /// <summary>
    /// Hash canónico del carrito: los items se ordenan para que un reordenado
    /// no parezca un payload distinto. Se guarda en el outbox como recibo.
    /// </summary>
    private static string CalcularHashPayload(CreateVentaPosDto request)
    {
        var canonico = new
        {
            request.TipoVenta,
            request.TipoComprobante,
            request.MedioPago,
            request.MontoRecibido,
            request.RequiereEnvio,
            Cliente = request.Cliente is null
                ? null
                : new
                {
                    request.Cliente.ClienteId,
                    request.Cliente.TipoDoc,
                    request.Cliente.NumeroDoc,
                    request.Cliente.Nombre
                },
            DatosEnvio = request.DatosEnvio is null
                ? null
                : new
                {
                    request.DatosEnvio.ClienteTelefono,
                    request.DatosEnvio.DireccionEntrega,
                    request.DatosEnvio.Distrito,
                    request.DatosEnvio.ReferenciaUbicacion,
                    request.DatosEnvio.NotasEspeciales,
                    request.DatosEnvio.PesoTotalKg,
                    request.DatosEnvio.VolumenTotalM3
                },
            Items = request.Items
                .OrderBy(item => item.ProductoId)
                .ThenBy(item => item.Sku, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.TipoItem, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Cantidad)
                .Select(item => new
                {
                    item.ProductoId,
                    item.Sku,
                    item.TipoItem,
                    item.Cantidad,
                    item.PrecioUnitario
                })
                .ToList()
        };

        var json = JsonSerializer.Serialize(canonico);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }

    private static string? NormalizarIdempotencyKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        var normalizada = key.Trim();
        if (normalizada.Length > 200 || normalizada.Any(char.IsControl))
            throw new CommercialDomainException("La clave de idempotencia debe tener entre 1 y 200 caracteres imprimibles.");

        return normalizada;
    }

    private static string BuildCodigoVenta() =>
        $"VTA-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..22].ToUpperInvariant();

    private static string BuildCodigoVenta(string idempotencyKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"commercial-sale|{idempotencyKey}"));
        // 3 + 24 = 27 caracteres: cabe en sale_code (varchar(40)).
        return "ID-" + Convert.ToHexString(hash.AsSpan(0, 12));
    }

    private static Guid IdDeterminista(string idempotencyKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"commercial-sale-id|{idempotencyKey}"));
        return new Guid(hash.AsSpan(0, 16));
    }

    /// <summary>
    /// Un TaskCanceledException de HttpClient suele ser un timeout, no una
    /// cancelación del llamador: en ese caso sí debe haber compensación/outbox.
    /// </summary>
    private static bool EsCancelacionDelLlamador(Exception exception, CancellationToken cancellationToken) =>
        exception is OperationCanceledException && cancellationToken.IsCancellationRequested;

    private static bool EsConflictoUnico(Exception exception)
    {
        for (Exception? actual = exception; actual is not null; actual = actual.InnerException)
        {
            var sqlState = actual.GetType().GetProperty("SqlState")?.GetValue(actual)?.ToString();
            if (string.Equals(sqlState, "23505", StringComparison.Ordinal))
                return true;

            var mensaje = actual.Message;
            if (mensaje.Contains("23505", StringComparison.OrdinalIgnoreCase)
                || mensaje.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
