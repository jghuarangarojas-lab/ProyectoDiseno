using System.Globalization;
using System.Text;
using MsInventory.Application.Abstractions;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;
using MsInventory.Domain.Abstractions;
using MsInventory.Domain.Entities;
using MsInventory.Domain.Enums;
using MsInventory.Domain.Events;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Application.Services;

public sealed class InventoryManagementService : IInventoryManagementService
{
    private const string EvidenceFolder = "evidence";
    private const int DefaultExpirationThresholdDays = 15;

    private readonly IInventoryCatalogRepository _repository;
    private readonly IFileStorageService _fileStorage;
    private readonly IInventoryAlertNotifier _alertNotifier;
    private readonly IInventoryUnitOfWork _unitOfWork;

    public InventoryManagementService(
        IInventoryCatalogRepository repository,
        IFileStorageService fileStorage,
        IInventoryAlertNotifier alertNotifier,
        IInventoryUnitOfWork unitOfWork)
    {
        _repository = repository;
        _fileStorage = fileStorage;
        _alertNotifier = alertNotifier;
        _unitOfWork = unitOfWork;
    }

    // -----------------------------------------------------------------------
    // Catálogo unificado
    // -----------------------------------------------------------------------

    public async Task<IReadOnlyList<CatalogItemDto>> GetCatalogAsync(
        string? search,
        Guid? categoriaId,
        string? tipo,
        CancellationToken cancellationToken = default)
    {
        var tipoCatalogo = InventoryEnumParser.ParseOptional<TipoCatalogo>(tipo, "tipo");
        var termino = NormalizeForSearch(search);

        var species = await _repository.GetEspeciesAsync(search, categoriaId, true, cancellationToken);
        var supplies = await _repository.GetProductosInsumoAsync(null, false, cancellationToken);
        var lotes = await _repository.GetLotesAsync(null, EstadoLote.DisponibleVenta, null, null, cancellationToken);

        var stockPorEspecie = lotes
            .GroupBy(l => l.EspecieId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.CantidadActual));
        var lotesPorEspecie = lotes.GroupBy(l => l.EspecieId).ToDictionary(g => g.Key, g => g.Count());

        var items = new List<CatalogItemDto>();

        if (tipoCatalogo is null or TipoCatalogo.Planta)
        {
            items.AddRange(species.Select(specie =>
            {
                var categoriaNombre = specie.Categoria?.Nombre ?? "Plantas";
                var stock = stockPorEspecie.GetValueOrDefault(specie.Id);
                return new CatalogItemDto(
                    specie.Id,
                    specie.Sku,
                    specie.NombreComun,
                    specie.NombreCientifico,
                    categoriaNombre,
                    TipoCatalogo.Planta.ToString(),
                    specie.TipoPlanta.ToString(),
                    specie.PrecioUnitario,
                    stock,
                    "unidad",
                    specie.ImagenUrl,
                    lotesPorEspecie.GetValueOrDefault(specie.Id),
                    specie.Id,
                    null);
            }));
        }

        if (tipoCatalogo is null or TipoCatalogo.Insumo)
        {
            items.AddRange(supplies
                .Where(s => !categoriaId.HasValue || s.CategoriaId == categoriaId.Value)
                .Select(supply => new CatalogItemDto(
                    supply.Id,
                    supply.Sku,
                    supply.Nombre,
                    null,
                    supply.Categoria?.Nombre ?? supply.TipoInsumo.ToString(),
                    TipoCatalogo.Insumo.ToString(),
                    supply.TipoInsumo.ToString(),
                    supply.PrecioUnitario,
                    supply.StockActual,
                    supply.UnidadMedida,
                    supply.ImagenUrl,
                    0,
                    null,
                    supply.Id)));
        }

        if (!string.IsNullOrEmpty(termino))
        {
            items = items
                .Where(item =>
                    NormalizeForSearch(item.Sku).Contains(termino, StringComparison.Ordinal) ||
                    NormalizeForSearch(item.Nombre).Contains(termino, StringComparison.Ordinal) ||
                    NormalizeForSearch(item.Categoria).Contains(termino, StringComparison.Ordinal) ||
                    NormalizeForSearch(item.NombreCientifico ?? string.Empty).Contains(termino, StringComparison.Ordinal))
                .ToList();
        }

        return items
            .Where(item => item.StockDisponible > 0 || tipoCatalogo == TipoCatalogo.Insumo)
            .OrderBy(item => item.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    // -----------------------------------------------------------------------
    // Categorías y especies
    // -----------------------------------------------------------------------

    public async Task<IReadOnlyList<CategoriaDto>> GetCategoriasAsync(CancellationToken cancellationToken = default)
    {
        var categorias = await _repository.GetCategoriasAsync(true, cancellationToken);
        return categorias.Select(MapCategoria).ToList();
    }

    public async Task<CategoriaDto> CreateCategoriaAsync(CreateCategoriaDto request, CancellationToken cancellationToken = default)
    {
        var tipo = InventoryEnumParser.Parse<TipoCatalogo>(request.TipoCatalogo, "tipoCatalogo");
        var categoria = Categoria.Crear(request.Nombre, tipo, request.Descripcion);

        await _repository.AddCategoriaAsync(categoria, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapCategoria(categoria);
    }

    public async Task<IReadOnlyList<EspecieVegetalDto>> GetEspeciesAsync(
        string? search,
        Guid? categoriaId,
        CancellationToken cancellationToken = default)
    {
        var especies = await _repository.GetEspeciesAsync(search, categoriaId, true, cancellationToken);
        var lotes = await _repository.GetLotesAsync(null, EstadoLote.DisponibleVenta, null, null, cancellationToken);
        var stock = lotes.GroupBy(l => l.EspecieId).ToDictionary(g => g.Key, g => g.Sum(l => l.CantidadActual));

        return especies.Select(e => new EspecieVegetalDto(
            e.Id,
            e.CategoriaId,
            e.Sku,
            e.NombreComun,
            e.NombreCientifico,
            e.TipoPlanta.ToString(),
            e.TiempoMaduracionDias,
            e.PrecioUnitario,
            e.ImagenUrl,
            e.Activo,
            stock.GetValueOrDefault(e.Id))).ToList();
    }

    public async Task<EspecieVegetalDto> CreateEspecieAsync(CreateEspecieVegetalDto request, CancellationToken cancellationToken = default)
    {
        var categoria = await _repository.GetCategoriaByIdAsync(request.CategoriaId, cancellationToken)
            ?? throw new InventoryEntityNotFoundException("la categoría", request.CategoriaId);
        if (!categoria.Activo || categoria.TipoCatalogo != TipoCatalogo.Planta)
            throw new DomainException("La categoría indicada no es una categoría de plantas activa.");

        var tipoPlanta = InventoryEnumParser.Parse<TipoPlanta>(request.TipoPlanta, "tipoPlanta");
        var especie = EspecieVegetal.Crear(
            request.CategoriaId,
            request.Sku,
            request.NombreComun,
            request.NombreCientifico,
            tipoPlanta,
            request.TiempoMaduracionDias,
            request.PrecioUnitario,
            request.ImagenUrl);

        await _repository.AddEspecieAsync(especie, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return new EspecieVegetalDto(
            especie.Id, especie.CategoriaId, especie.Sku, especie.NombreComun, especie.NombreCientifico,
            especie.TipoPlanta.ToString(), especie.TiempoMaduracionDias, especie.PrecioUnitario,
            especie.ImagenUrl, especie.Activo, 0);
    }

    // -----------------------------------------------------------------------
    // Lotes
    // -----------------------------------------------------------------------

    public async Task<IReadOnlyList<LoteCultivoDto>> GetLotesAsync(
        Guid? especieId,
        string? estado,
        string? sector,
        int? proximosAVencerDias,
        CancellationToken cancellationToken = default)
    {
        var estadoParsed = InventoryEnumParser.ParseOptional<EstadoLote>(estado, "estado");
        var lotes = await _repository.GetLotesAsync(especieId, estadoParsed, sector, proximosAVencerDias, cancellationToken);
        var dto = lotes.Select(l => MapLote(l, proximosAVencerDias ?? DefaultExpirationThresholdDays)).ToList();

        if (proximosAVencerDias.HasValue)
            await NotifyExpiringLotesAsync(lotes, proximosAVencerDias.Value, cancellationToken);

        return dto;
    }

    public async Task<LoteCultivoDto> CreateLoteAsync(CreateLoteCultivoDto request, CancellationToken cancellationToken = default)
    {
        var especie = await _repository.GetEspecieByIdAsync(request.EspecieId, cancellationToken)
            ?? throw new InventoryEntityNotFoundException("la especie", request.EspecieId);

        var estado = InventoryEnumParser.Parse<EstadoLote>(request.Estado, "estado");
        var lote = LoteCultivo.Crear(
            request.CodigoLote,
            request.EspecieId,
            request.CantidadInicial,
            request.FechaSiembra,
            request.FechaVencimiento,
            estado,
            request.Sector,
            request.NaveInvernadero,
            request.MesaBancal);

        await _repository.AddLoteAsync(lote, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        await NotifyExpiringLotesAsync(new[] { lote }, DefaultExpirationThresholdDays, cancellationToken);

        return MapLote(lote, DefaultExpirationThresholdDays, especie);
    }

    public async Task<LoteCultivoDto> UpdateLoteStatusLocationAsync(Guid id, UpdateLoteDto request, CancellationToken cancellationToken = default)
    {
        var estado = InventoryEnumParser.ParseOptional<EstadoLote>(request.Estado, "estado");
        var lote = await _repository.GetLoteByIdAsync(id, cancellationToken)
            ?? throw new InventoryEntityNotFoundException("el lote", id);

        lote.ActualizarEstadoYUbicacion(estado, request.Sector, request.NaveInvernadero, request.MesaBancal);
        await _repository.SaveChangesAsync(cancellationToken);

        if (estado == EstadoLote.DisponibleVenta)
            await NotifyExpiringLotesAsync(new[] { lote }, DefaultExpirationThresholdDays, cancellationToken);

        var especie = await _repository.GetEspecieByIdAsync(lote.EspecieId, cancellationToken);
        return MapLote(lote, DefaultExpirationThresholdDays, especie);
    }

    // -----------------------------------------------------------------------
    // Mermas
    // -----------------------------------------------------------------------

    public async Task<RegistroMermaDto> CreateRegistroMermaAsync(
        CreateRegistroMermaCommand command,
        CancellationToken cancellationToken = default)
    {
        var lote = await _repository.GetLoteByIdAsync(command.LoteId, cancellationToken)
            ?? throw new InventoryEntityNotFoundException("el lote", command.LoteId);

        var causa = InventoryEnumParser.Parse<CausaMerma>(command.Causa, "causa");

        // Validación temprana para no persistir evidencia huérfana.
        if (command.CantidadAfectada <= 0)
            throw new DomainException("La cantidad afectada debe ser mayor a cero.");
        if (command.CantidadAfectada > lote.CantidadActual)
            throw new DomainException(
                $"La merma ({command.CantidadAfectada}) supera el stock actual del lote '{lote.CodigoLote}' ({lote.CantidadActual}).");

        if (command.EvidenciaFotoStream is null || command.EvidenciaFotoStream.Length == 0)
            throw new DomainException("La evidencia fotográfica es obligatoria para registrar una merma.");

        var fileName = string.IsNullOrWhiteSpace(command.EvidenciaFotoFileName)
            ? $"{Guid.NewGuid():N}.jpg"
            : Path.GetFileName(command.EvidenciaFotoFileName);

        var fotoUrl = await _fileStorage.SaveAsync(
            command.EvidenciaFotoStream, fileName, EvidenceFolder, cancellationToken);

        var registro = RegistroMerma.Crear(
            command.LoteId,
            command.CantidadAfectada,
            causa,
            fotoUrl,
            command.RegistradoPorUserId,
            command.Observaciones);

        lote.RegistrarMerma(command.CantidadAfectada);

        await _repository.AddRegistroMermaAsync(registro, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapMerma(registro, lote);
    }

    public async Task<IReadOnlyList<RegistroMermaDto>> GetRegistrosMermaAsync(
        Guid? loteId,
        string? causa,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        CancellationToken cancellationToken = default)
    {
        var causaParsed = InventoryEnumParser.ParseOptional<CausaMerma>(causa, "causa");
        var registros = await _repository.GetRegistrosMermaAsync(loteId, causaParsed, fechaInicio, fechaFin, cancellationToken);
        return registros.Select(registro => MapMerma(registro)).ToList();
    }

    // -----------------------------------------------------------------------
    // Insumos
    // -----------------------------------------------------------------------

    public async Task<IReadOnlyList<ProductoInsumoDto>> GetProductosInsumoAsync(
        string? tipoInsumo,
        bool soloBajoStock,
        CancellationToken cancellationToken = default)
    {
        var tipo = InventoryEnumParser.ParseOptional<TipoInsumo>(tipoInsumo, "tipoInsumo");
        var productos = await _repository.GetProductosInsumoAsync(tipo, soloBajoStock, cancellationToken);
        return productos.Select(MapProductoInsumo).ToList();
    }

    public async Task<ProductoInsumoDto> CreateProductoInsumoAsync(CreateProductoInsumoDto request, CancellationToken cancellationToken = default)
    {
        var categoria = await _repository.GetCategoriaByIdAsync(request.CategoriaId, cancellationToken)
            ?? throw new InventoryEntityNotFoundException("la categoría", request.CategoriaId);
        if (!categoria.Activo || categoria.TipoCatalogo != TipoCatalogo.Insumo)
            throw new DomainException("La categoría indicada no es una categoría de insumos activa.");

        var tipo = InventoryEnumParser.Parse<TipoInsumo>(request.TipoInsumo, "tipoInsumo");
        var producto = ProductoInsumo.Crear(
            request.CategoriaId, request.Sku, request.Nombre, tipo,
            request.StockActual, request.StockMinimo, request.PrecioUnitario,
            request.UnidadMedida, request.FechaVencimiento, request.ImagenUrl);

        await _repository.AddProductoInsumoAsync(producto, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapProductoInsumo(producto);
    }

    public async Task<ProductoInsumoDto> RestockProductoInsumoAsync(Guid id, RestockInsumoDto request, CancellationToken cancellationToken = default)
    {
        var producto = await _repository.GetProductoInsumoByIdAsync(id, cancellationToken)
            ?? throw new InventoryEntityNotFoundException("el insumo", id);

        producto.Restock(request.CantidadIngreso, request.NuevaFechaVencimiento);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapProductoInsumo(producto);
    }

    // -----------------------------------------------------------------------
    // Stock POS (FEFO) y anulaciones
    // -----------------------------------------------------------------------

    public async Task<StockBatchResultDto> DeductStockBatchAsync(
        DeductStockBatchDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Items is null || request.Items.Count == 0)
            throw new DomainException("La venta debe incluir al menos un item.");

        var resultados = new List<StockBatchItemResultDto>();
        var alertas = new List<LowStockDetectedEvent>();

        await using var transaction = _unitOfWork;
        await transaction.BeginAsync(cancellationToken);

        try
        {
            foreach (var item in request.Items)
            {
                var tipo = ParseTipoItem(item.TipoItem);

                if (tipo == TipoItemStock.Especie)
                {
                    var cantidad = RequireWholeQuantity(item.Cantidad, item.ProductoId);
                    var lotes = await _repository.GetLotesDisponiblesParaEspecieAsync(item.ProductoId, cancellationToken);
                    var restante = cantidad;

                    foreach (var lote in lotes)
                    {
                        if (restante == 0)
                            break;

                        var aDescontar = Math.Min(restante, lote.CantidadActual);
                        lote.DescontarStock(aDescontar);
                        restante -= aDescontar;

                        resultados.Add(new StockBatchItemResultDto(
                            item.ProductoId,
                            TipoItemStock.Especie.ToString(),
                            aDescontar,
                            lote.Estado.ToString(),
                            lote.CodigoLote,
                            lote.CantidadActual));
                    }

                    if (restante > 0)
                        throw new DomainException(
                            $"Stock insuficiente para la especie '{item.ProductoId}': faltan {restante} unidades (criterio FEFO).");
                }
                else
                {
                    var producto = await _repository.GetProductoInsumoByIdAsync(item.ProductoId, cancellationToken)
                        ?? throw new InventoryEntityNotFoundException("el insumo", item.ProductoId);

                    producto.DescontarStock(item.Cantidad);

                    resultados.Add(new StockBatchItemResultDto(
                        item.ProductoId,
                        TipoItemStock.Insumo.ToString(),
                        item.Cantidad,
                        producto.EstadoParaContrato(),
                        null,
                        producto.StockActual));

                    var evento = producto.ConsumirLowStockEvent();
                    if (evento is not null)
                        alertas.Add(evento);
                }
            }

            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        foreach (var alerta in alertas)
            await _alertNotifier.NotifyLowStockAsync(alerta, cancellationToken);

        return new StockBatchResultDto(request.VentaId, resultados, alertas.Select(MapAlert).ToList());
    }

    public async Task<StockBatchResultDto> ReleaseStockBatchAsync(
        ReleaseStockBatchDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Items is null || request.Items.Count == 0)
            throw new DomainException("La anulación debe incluir al menos un item.");

        var resultados = new List<StockBatchItemResultDto>();

        await using var transaction = _unitOfWork;
        await transaction.BeginAsync(cancellationToken);

        try
        {
            foreach (var item in request.Items)
            {
                var tipo = ParseTipoItem(item.TipoItem);

                if (tipo == TipoItemStock.Especie)
                {
                    var cantidad = RequireWholeQuantity(item.Cantidad, item.ProductoId);
                    var lotes = await _repository.GetLotesDisponiblesParaEspecieAsync(item.ProductoId, cancellationToken);
                    var lote = lotes.FirstOrDefault()
                        ?? throw new DomainException($"No existe un lote al que reintegrar la especie '{item.ProductoId}'.");

                    lote.ReintegrarStock(cantidad);

                    resultados.Add(new StockBatchItemResultDto(
                        item.ProductoId,
                        TipoItemStock.Especie.ToString(),
                        cantidad,
                        lote.Estado.ToString(),
                        lote.CodigoLote,
                        lote.CantidadActual));
                }
                else
                {
                    var producto = await _repository.GetProductoInsumoByIdAsync(item.ProductoId, cancellationToken)
                        ?? throw new InventoryEntityNotFoundException("el insumo", item.ProductoId);

                    producto.Restock(item.Cantidad);

                    resultados.Add(new StockBatchItemResultDto(
                        item.ProductoId,
                        TipoItemStock.Insumo.ToString(),
                        item.Cantidad,
                        producto.EstadoParaContrato(),
                        null,
                        producto.StockActual));
                }
            }

            await _repository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return new StockBatchResultDto(request.VentaId, resultados, Array.Empty<LowStockAlertDto>());
    }

    public async Task<InventoryDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var lotes = await _repository.GetLotesAsync(null, null, null, null, cancellationToken);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var limite = hoy.AddDays(DefaultExpirationThresholdDays);

        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var mermas = await _repository.GetRegistrosMermaAsync(null, null, inicioMes, DateTime.UtcNow, cancellationToken);
        var insumosBajoStock = await _repository.GetProductosInsumoAsync(null, true, cancellationToken);

        return new InventoryDashboardDto(
            lotes.Where(l => l.Estado == EstadoLote.DisponibleVenta).Sum(l => l.CantidadActual),
            lotes.Count(l => l.FechaVencimiento >= hoy && l.FechaVencimiento <= limite && l.Estado != EstadoLote.Vencido),
            lotes.Count(l => l.FechaVencimiento < hoy || l.Estado == EstadoLote.Vencido),
            mermas.Sum(m => m.CantidadAfectada),
            insumosBajoStock.Count);
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static int RequireWholeQuantity(decimal cantidad, Guid productoId)
    {
        if (cantidad != decimal.Truncate(cantidad) || cantidad > int.MaxValue)
            throw new DomainException(
                $"La cantidad de la especie '{productoId}' debe ser un número entero de unidades.");

        return (int)cantidad;
    }

    private static TipoItemStock ParseTipoItem(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("El campo 'tipoItem' es obligatorio.");

        var normalizado = NormalizeForSearch(value);
        if (normalizado is "especie" or "planta" or "producto" or "specie")
            return TipoItemStock.Especie;
        if (normalizado is "insumo" or "supply" or "consumible")
            return TipoItemStock.Insumo;

        throw new DomainException(
            $"Valor inválido para 'tipoItem': '{value}'. Válidos: Especie, Insumo.");
    }

    private async Task NotifyExpiringLotesAsync(
        IEnumerable<LoteCultivo> lotes,
        int diasUmbral,
        CancellationToken cancellationToken)
    {
        foreach (var lote in lotes)
        {
            var nivel = lote.ObtenerNivelAlerta(diasUmbral);
            if (nivel == NivelAlertaVencimiento.Normal)
                continue;

            await _alertNotifier.NotifyExpirationAsync(new ExpirationDetectedEvent(
                lote.Id,
                lote.CodigoLote,
                lote.EspecieId,
                lote.DiasParaVencimiento(),
                lote.FechaVencimiento,
                nivel.ToString()), cancellationToken);
        }
    }

    private static CatalogItemDto WithEspecie(CatalogItemDto item, EspecieVegetal? especie) => item;

    private static CategoriaDto MapCategoria(Categoria categoria) => new(
        categoria.Id,
        categoria.Nombre,
        categoria.Descripcion,
        categoria.TipoCatalogo.ToString(),
        categoria.Activo);

    private static LoteCultivoDto MapLote(LoteCultivo lote, int diasUmbral, EspecieVegetal? especie = null) => new(
        lote.Id,
        lote.CodigoLote,
        lote.EspecieId,
        especie?.NombreComun ?? lote.Especie?.NombreComun ?? string.Empty,
        especie?.Sku ?? lote.Especie?.Sku ?? string.Empty,
        lote.CantidadInicial,
        lote.CantidadActual,
        lote.FechaSiembra,
        lote.FechaVencimiento,
        lote.Estado.ToString(),
        lote.Sector,
        lote.NaveInvernadero,
        lote.MesaBancal,
        lote.DiasParaVencimiento(),
        lote.ObtenerNivelAlerta(diasUmbral).ToString());

    private static RegistroMermaDto MapMerma(RegistroMerma registro, LoteCultivo? lote = null) => new(
        registro.Id,
        registro.LoteId,
        lote?.CodigoLote ?? registro.Lote?.CodigoLote ?? string.Empty,
        registro.CantidadAfectada,
        registro.Causa.ToString(),
        registro.FechaRegistro,
        registro.EvidenciaFotograficaUrl,
        registro.Observaciones,
        registro.RegistradoPorUserId);

    private static ProductoInsumoDto MapProductoInsumo(ProductoInsumo producto) => new(
        producto.Id,
        producto.CategoriaId,
        producto.Sku,
        producto.Nombre,
        producto.TipoInsumo.ToString(),
        producto.StockActual,
        producto.StockMinimo,
        producto.PrecioUnitario,
        producto.UnidadMedida,
        producto.FechaVencimiento,
        producto.ImagenUrl,
        producto.Activo,
        producto.EstaBajoStockMinimo,
        producto.FechaVencimiento?.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber ?? int.MaxValue);

    private static LowStockAlertDto MapAlert(LowStockDetectedEvent e) => new(
        e.ProductId, e.Sku, e.CommonName, e.Category,
        e.StockAvailable, e.StockMinimum, e.SuggestedOrderQuantity);

    private static string NormalizeForSearch(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : new string(value
                .Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray())
                .Replace('ñ', 'n').Replace('Ñ', 'N')
                .ToLowerInvariant().Trim();
}

/// <summary>Extensión local para exponer un estado legible del insumo en el contrato.</summary>
internal static class ProductoInsumoContractExtensions
{
    internal static string EstadoParaContrato(this ProductoInsumo producto) =>
        producto.EstaBajoStockMinimo ? "StockCritico" : "StockNormal";
}
