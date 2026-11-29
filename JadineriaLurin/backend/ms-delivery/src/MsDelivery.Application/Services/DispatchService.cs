using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MsDelivery.Application.Abstractions;
using MsDelivery.Application.DTOs;
using MsDelivery.Application.Interfaces;
using MsDelivery.Application.Validation;
using MsDelivery.Domain.Abstractions;
using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;
using MsDelivery.Domain.Exceptions;

namespace MsDelivery.Application.Services;

/// <summary>
/// Casos de uso de planificación, ejecución en campo y comprobante de entrega.
/// Conserva el modelo legado (DeliveryOrder/Driver) para las operaciones POS ya
/// existentes y añade el modelo de última milla (Vehiculo/Ruta/Orden/POD).
/// </summary>
public sealed class DispatchService : IDispatchService
{
    private const string FotoFolder = "deliveries/pod/photos";
    private const string ConstanciaFolder = "deliveries/pod/constancias";
    private const string IncidenciaFolder = "deliveries/pod/incidencias";

    private readonly IDeliveryRepository _repository;
    private readonly IFileStorageService _fileStorage;
    private readonly IPodPdfGenerator _pdfGenerator;
    private readonly IWhatsAppNotificationService _notifications;
    private readonly ICommercialClient _commercialClient;
    private readonly ILogger<DispatchService> _logger;
    private readonly PodUploadOptions _podUploadOptions;

    public DispatchService(
        IDeliveryRepository repository,
        IFileStorageService fileStorage,
        IPodPdfGenerator pdfGenerator,
        IWhatsAppNotificationService notifications,
        ICommercialClient commercialClient,
        ILogger<DispatchService> logger,
        IOptions<PodUploadOptions>? podUploadOptions = null)
    {
        _repository = repository;
        _fileStorage = fileStorage;
        _pdfGenerator = pdfGenerator;
        _notifications = notifications;
        _commercialClient = commercialClient;
        _logger = logger;
        _podUploadOptions = podUploadOptions?.Value ?? new PodUploadOptions();
    }

    // ----------------------------- Flota -----------------------------

    public async Task<IReadOnlyList<VehiculoDto>> GetVehiculosAsync(
        bool? soloDisponibles = null,
        CancellationToken cancellationToken = default)
    {
        var vehiculos = await _repository.GetVehiculosAsync(soloDisponibles, cancellationToken);
        return vehiculos.Select(v => v.ToDto()).ToList();
    }

    public async Task<VehiculoDto> CreateVehiculoAsync(
        CreateVehiculoDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var placa = request.Placa.Trim().ToUpperInvariant();

        if (await _repository.GetVehiculoByPlacaAsync(placa, cancellationToken) is not null)
            throw new ConflictoDominioException($"Ya existe un vehículo registrado con la placa '{placa}'.");

        var vehiculo = new Vehiculo
        {
            Id = Guid.NewGuid(),
            Placa = placa,
            MarcaModelo = request.MarcaModelo.Trim(),
            CapacidadKg = request.CapacidadKg,
            CapacidadVolumenM3 = request.CapacidadVolumenM3,
            Estado = EstadoVehiculo.Disponible,
            Activo = true
        };
        vehiculo.ValidarDatos();

        await _repository.AddVehiculoAsync(vehiculo, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Vehículo {Placa} registrado con id {VehiculoId}.", vehiculo.Placa, vehiculo.Id);
        return vehiculo.ToDto();
    }

    // ------------------------- Órdenes / POD -------------------------

    public async Task<IReadOnlyList<OrdenDespachoDto>> GetOrdenesPendientesAsync(
        string? distrito = null,
        CancellationToken cancellationToken = default)
    {
        var ordenes = await _repository.GetOrdenesPendientesAsync(distrito, cancellationToken);
        return ordenes.Select(o => o.ToDto()).ToList();
    }

    public async Task<OrdenDespachoDto> CreateOrdenFromSaleAsync(
        CreateOrdenFromSaleDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ventaId = request.VentaId ?? request.SaleId ?? Guid.Empty;
        if (ventaId == Guid.Empty)
            throw new DomainException("La orden debe indicar la venta de origen (ventaId).");

        if (await _repository.GetOrdenDespachoByVentaIdAsync(ventaId, cancellationToken) is not null)
            throw new ConflictoDominioException($"Ya existe una orden de despacho para la venta '{ventaId}'.");

        // Enriquecimiento opcional desde ms-commercial. Si el microservicio no
        // responde, la orden se crea igualmente con los datos del payload.
        var saleInfo = await TryGetSaleInfoAsync(ventaId, cancellationToken);

        var clienteNombre = FirstNonEmpty(
            request.ClienteNombre,
            saleInfo?.ClienteNombre,
            "Cliente Jardinería Lurín");
        var clienteTelefono = FirstNonEmpty(request.ClienteTelefono, request.Phone, saleInfo?.ClienteTelefono);
        var direccionEntrega = FirstNonEmpty(request.DireccionEntrega, request.Address);
        var distrito = FirstNonEmpty(request.Distrito, request.District, "Lurín");
        var referencia = FirstNonEmpty(request.ReferenciaUbicacion, request.Reference);
        var notas = FirstNonEmpty(request.NotasEspeciales, request.Notes);
        var peso = request.PesoKg != 0 ? request.PesoKg : request.WeightKg;
        var volumen = request.VolumenM3 != 0 ? request.VolumenM3 : request.VolumeM3;

        Guid? proyectoId = request.ProyectoId;
        if (proyectoId is null && Guid.TryParse(saleInfo?.ProyectoId, out var proyectoParseado))
            proyectoId = proyectoParseado;

        var orden = new OrdenDespacho
        {
            Id = Guid.NewGuid(),
            RutaDespachoId = null,
            VentaId = ventaId,
            ProyectoId = proyectoId,
            ClienteNombre = clienteNombre,
            ClienteTelefono = clienteTelefono,
            DireccionEntrega = direccionEntrega,
            Distrito = distrito,
            ReferenciaUbicacion = referencia,
            NotasEspeciales = notas,
            PesoKg = peso,
            VolumenM3 = volumen,
            OrdenSecuencia = 0,
            Estado = EstadoOrdenDespacho.PendienteConsolidacion
        };
        orden.ValidarDatos();

        await _repository.AddOrdenDespachoAsync(orden, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Orden {OrdenId} creada desde venta {VentaId} ({Peso} kg / {Volumen} m3).",
            orden.Id, ventaId, peso, volumen);

        return orden.ToDto();
    }

    // ----------------------------- Rutas -----------------------------

    public async Task<RutaDetailDto> CreateRutaAsync(
        CreateRutaDespachoDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var vehiculo = await _repository.GetVehiculoByIdAsync(request.VehiculoId, cancellationToken)
            ?? throw new VehiculoNotFoundException(request.VehiculoId);

        var repartidor = await _repository.GetDriverByIdAsync(request.RepartidorId, cancellationToken: cancellationToken)
            ?? throw new DriverNotFoundException(request.RepartidorId);

        if (!repartidor.IsActive)
            throw new DomainException($"El repartidor '{repartidor.Name}' no está activo.");

        var ids = request.OrdenesIds.Distinct().ToList();
        if (ids.Count == 0)
            throw new DomainException("Debe seleccionar al menos una orden para la ruta.");

        var ordenes = await _repository.GetOrdenesByIdsAsync(ids, cancellationToken);
        if (ordenes.Count != ids.Count)
        {
            var faltantes = ids.Except(ordenes.Select(o => o.Id)).ToList();
            throw new DomainException($"No se encontraron las órdenes: {string.Join(", ", faltantes)}.");
        }

        var noPendientes = ordenes
            .Where(o => o.Estado != EstadoOrdenDespacho.PendienteConsolidacion)
            .Select(o => o.Id)
            .ToList();
        if (noPendientes.Count > 0)
            throw new ConflictoDominioException(
                $"Las órdenes {string.Join(", ", noPendientes)} no están pendientes de consolidación.");

        var ruta = new RutaDespacho
        {
            Id = Guid.NewGuid(),
            CodigoRuta = GenerarCodigoRuta(request.FechaDespacho),
            VehiculoId = vehiculo.Id,
            Vehiculo = vehiculo,
            RepartidorId = repartidor.Id,
            FechaDespacho = request.FechaDespacho,
            ZonaDestino = request.ZonaDestino.Trim(),
            EstadoRuta = EstadoRuta.Planificada
        };
        ruta.ValidarDatos();

        vehiculo.AsignarRuta();
        foreach (var orden in ordenes.OrderBy(o => o.VentaId))
            ruta.AgregarOrden(orden, vehiculo);

        await _repository.AddRutaAsync(ruta, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Ruta {CodigoRuta} creada con {Cantidad} paradas, {Peso} kg y {Volumen} m3.",
            ruta.CodigoRuta, ruta.Ordenes.Count, ruta.PesoTotalAsignadoKg, ruta.VolumenTotalAsignadoM3);

        return MapRutaDetail(ruta, repartidor);
    }

    public async Task<IReadOnlyList<RutaSummaryDto>> GetRutasAsync(
        DateOnly? fecha = null,
        Guid? repartidorId = null,
        string? estado = null,
        CancellationToken cancellationToken = default)
    {
        EstadoRuta? estadoRuta = string.IsNullOrWhiteSpace(estado) ? null : EstadoRutaExtensions.FromCode(estado);
        var rutas = await _repository.GetRutasAsync(fecha, repartidorId, estadoRuta, cancellationToken);
        var repartidores = await _repository.GetDriversAsync(cancellationToken: cancellationToken);
        var nombres = repartidores.ToDictionary(d => d.Id, d => d.Name);

        return rutas.Select(ruta => new RutaSummaryDto(
            ruta.Id,
            ruta.CodigoRuta,
            ruta.FechaDespacho,
            ruta.ZonaDestino,
            ruta.EstadoRuta.ToCode(),
            ruta.VehiculoId,
            ruta.Vehiculo?.Placa,
            ruta.RepartidorId,
            nombres.GetValueOrDefault(ruta.RepartidorId),
            ruta.Ordenes.Count,
            ruta.Ordenes.Count(o => o.EstaFinalizada),
            ruta.PesoTotalAsignadoKg,
            ruta.VolumenTotalAsignadoM3)).ToList();
    }

    public async Task<RutaDetailDto?> GetRutaAsync(Guid rutaId, CancellationToken cancellationToken = default)
    {
        var ruta = await _repository.GetRutaByIdAsync(rutaId, cancellationToken);
        if (ruta is null)
            return null;

        var repartidor = await _repository.GetDriverByIdAsync(ruta.RepartidorId, cancellationToken: cancellationToken);
        return MapRutaDetail(ruta, repartidor);
    }

    public async Task<RutaDetailDto> ReorderStopsAsync(
        Guid rutaId,
        ReorderStopsDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ruta = await _repository.GetRutaByIdAsync(rutaId, cancellationToken)
            ?? throw new RutaDespachoNotFoundException(rutaId);

        var paradas = request.Paradas.ToList();
        if (paradas.GroupBy(p => p.OrdenDespachoId).Any(g => g.Count() > 1))
            throw new DomainException("Hay paradas duplicadas en la solicitud de reordenamiento.");

        var idsRuta = ruta.Ordenes.Select(o => o.Id).ToHashSet();
        var desconocidas = paradas.Where(p => !idsRuta.Contains(p.OrdenDespachoId)).ToList();
        if (desconocidas.Count > 0)
            throw new DomainException(
                $"Las paradas {string.Join(", ", desconocidas.Select(p => p.OrdenDespachoId))} no pertenecen a la ruta.");

        var secuencias = paradas.ToDictionary(p => p.OrdenDespachoId, p => p.NuevoOrdenSecuencia);
        ruta.Reordenar(secuencias);

        await _repository.SaveChangesAsync(cancellationToken);

        var repartidor = await _repository.GetDriverByIdAsync(ruta.RepartidorId, cancellationToken: cancellationToken);
        return MapRutaDetail(ruta, repartidor);
    }

    // -------------------- Ejecución en campo (POD) -------------------

    public async Task<OrdenDespachoDto> StartTransitAsync(
        Guid ordenId,
        CancellationToken cancellationToken = default)
    {
        var orden = await _repository.GetOrdenDespachoByIdAsync(ordenId, cancellationToken)
            ?? throw new OrdenDespachoNotFoundException(ordenId);

        orden.IniciarTransito();

        RutaDespacho? ruta = null;
        if (orden.RutaDespachoId.HasValue)
        {
            ruta = await _repository.GetRutaByIdAsync(orden.RutaDespachoId.Value, cancellationToken)
                ?? throw new RutaDespachoNotFoundException(orden.RutaDespachoId.Value);

            if (ruta.EstadoRuta == EstadoRuta.Planificada)
                ruta.Iniciar();
        }

        await _repository.SaveChangesAsync(cancellationToken);

        await SafeNotifyAsync(
            () => _notifications.NotifyInTransitAsync(
                orden.ClienteTelefono, orden.ClienteNombre, orden.DireccionEntrega, cancellationToken),
            "Notificación de traslado");

        _logger.LogInformation("Orden {OrdenId} pasó a EN_TRANSITO.", orden.Id);
        return orden.ToDto();
    }

    public async Task<OrdenDespachoDto> RegisterPodAsync(
        Guid ordenId,
        RegisterPodDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var coordenadasError = PodUploadValidator.ValidateCoordinates(
            request.Latitud, request.Longitud, _podUploadOptions);
        if (coordenadasError is not null)
        {
            throw new CoordenadasInvalidasException(request.Latitud, request.Longitud);
        }

        var orden = await _repository.GetOrdenDespachoByIdAsync(ordenId, cancellationToken)
            ?? throw new OrdenDespachoNotFoundException(ordenId);

        if (orden.Estado == EstadoOrdenDespacho.Entregado)
            throw new ConflictoDominioException("La orden ya fue entregada.");

        // Segunda barrera del geofence: el controlador no conoce el distrito de
        // la orden, pero el servicio sí. Un GPS válido en Lima pero lejos del
        // distrito de entrega no puede justificar el POD.
        var distanciaError = PodUploadValidator.ValidateDistrictDistance(
            request.Latitud, request.Longitud, orden.Distrito, _podUploadOptions);
        if (distanciaError is not null)
            throw new CoordenadasInvalidasException(request.Latitud, request.Longitud);

        var firmaBase64 = NormalizarBase64(request.FirmaClienteBase64);
        if (string.IsNullOrWhiteSpace(firmaBase64) ||
            !Convert.TryFromBase64String(firmaBase64, new byte[firmaBase64.Length], out _))
            throw new PruebaEntregaIncompletaException("la firma digital en Base64 es obligatoria y debe ser válida.");

        if (request.FotoStream is null || string.IsNullOrWhiteSpace(request.FotoFileName))
            throw new PruebaEntregaIncompletaException("la fotografía de evidencia es obligatoria.");

        if (request.FotoStream.CanSeek && request.FotoStream.Length > _podUploadOptions.MaxPhotoBytes)
            throw new DomainException($"La foto de evidencia no puede superar {_podUploadOptions.MaxPhotoBytes / (1024 * 1024)} MB.");

        using var fotoBuffer = new MemoryStream();
        await request.FotoStream.CopyToAsync(fotoBuffer, cancellationToken);
        fotoBuffer.Position = 0;

        // Segunda barrera: validar antes de guardar aunque el servicio se invoque
        // desde otro host que no pase por el controlador.
        var imagenError = PodUploadValidator.ValidateImage(fotoBuffer, _podUploadOptions);
        if (imagenError is not null)
        {
            throw new PruebaEntregaIncompletaException(imagenError);
        }

        fotoBuffer.Position = 0;

        var fotoUrl = await _fileStorage.SaveAsync(
            fotoBuffer, request.FotoFileName, FotoFolder, cancellationToken);

        var fechaEntrega = DateTime.UtcNow;
        var codigoConstancia = $"POD-{orden.Id:N}";
        var pdfBytes = _pdfGenerator.Generate(new PodPdfData(
            codigoConstancia,
            orden.ClienteNombre,
            orden.ClienteTelefono,
            orden.DireccionEntrega,
            orden.Distrito,
            orden.VentaId,
            fechaEntrega,
            request.Latitud,
            request.Longitud,
            Convert.FromBase64String(firmaBase64),
            fotoBuffer.ToArray(),
            request.Observaciones));

        using var pdfStream = new MemoryStream(pdfBytes);
        var constanciaUrl = await _fileStorage.SaveAsync(
            pdfStream, $"{codigoConstancia}.pdf", ConstanciaFolder, cancellationToken);

        var prueba = PruebaEntrega.Crear(
            orden.Id,
            firmaBase64,
            fotoUrl,
            request.Latitud,
            request.Longitud,
            fechaEntrega,
            constanciaUrl,
            request.Observaciones);

        await _repository.AddPruebaEntregaAsync(prueba, cancellationToken);
        orden.RegistrarEntrega(prueba);        // Invariante POD: firma + foto + GPS
        await _repository.SaveChangesAsync(cancellationToken);

        await CompletarRutaSiCorrespondeAsync(orden, cancellationToken);

        await SafeNotifyAsync(
            () => _notifications.NotifyDeliveredAsync(
                orden.ClienteTelefono,
                orden.ClienteNombre,
                fechaEntrega,
                constanciaUrl,
                cancellationToken),
            "Notificación de entrega");

        _logger.LogInformation(
            "POD registrado para orden {OrdenId}. Constancia: {ConstanciaUrl}.",
            orden.Id, constanciaUrl);

        return orden.ToDto();
    }

    public async Task<OrdenDespachoDto> RegisterFailedDeliveryAsync(
        Guid ordenId,
        RegisterFailedDeliveryDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var orden = await _repository.GetOrdenDespachoByIdAsync(ordenId, cancellationToken)
            ?? throw new OrdenDespachoNotFoundException(ordenId);

        string? fotoIncidenciaUrl = null;
        if (request.FotoStream is not null && !string.IsNullOrWhiteSpace(request.FotoFileName))
        {
            if (request.FotoStream.CanSeek && request.FotoStream.Length > _podUploadOptions.MaxPhotoBytes)
                throw new DomainException($"La foto de incidencia no puede superar {_podUploadOptions.MaxPhotoBytes / (1024 * 1024)} MB.");

            var imagenError = PodUploadValidator.ValidateImage(
                request.FotoStream, _podUploadOptions, "foto de incidencia");
            if (imagenError is not null)
                throw new DomainException(imagenError);

            if (request.FotoStream.CanSeek)
                request.FotoStream.Position = 0;

            fotoIncidenciaUrl = await _fileStorage.SaveAsync(
                request.FotoStream, request.FotoFileName, IncidenciaFolder, cancellationToken);
        }

        if (request.Reagendar)
        {
            orden.DevolverAPendienteConsolidacion();
            orden.FotoIncidenciaUrl = fotoIncidenciaUrl;
        }
        else
        {
            orden.MarcarFallido(request.MotivoFallo);
            orden.FotoIncidenciaUrl = fotoIncidenciaUrl;
        }

        await _repository.SaveChangesAsync(cancellationToken);

        await SafeNotifyAsync(
            () => _notifications.NotifyFailedAsync(
                orden.ClienteTelefono,
                orden.ClienteNombre,
                request.MotivoFallo,
                request.Reagendar,
                cancellationToken),
            "Notificación de incidencia");

        _logger.LogInformation(
            "Incidencia registrada para orden {OrdenId}. Reagendada: {Reagendar}.",
            orden.Id, request.Reagendar);

        return orden.ToDto();
    }

    // --------------------------- Helpers -----------------------------

    private async Task CompletarRutaSiCorrespondeAsync(
        OrdenDespacho orden,
        CancellationToken cancellationToken)
    {
        if (!orden.RutaDespachoId.HasValue)
            return;

        var ruta = await _repository.GetRutaByIdAsync(orden.RutaDespachoId.Value, cancellationToken);
        if (ruta is null || !ruta.TodasLasOrdenesFinalizadas())
            return;

        ruta.Completar();
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Ruta {CodigoRuta} marcada como COMPLETADA.", ruta.CodigoRuta);
    }

    private async Task<SaleInfoDto?> TryGetSaleInfoAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _commercialClient.GetSaleAsync(ventaId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex,
                "No se pudo consultar la venta {VentaId} en ms-commercial; se usan los datos del payload.",
                ventaId);
            return null;
        }
    }

    private async Task SafeNotifyAsync(Func<Task> action, string descripcion)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falló la {Descripcion} por WhatsApp.", descripcion);
        }
    }

    private static RutaDetailDto MapRutaDetail(RutaDespacho ruta, Driver? repartidor) => new(
        ruta.Id,
        ruta.CodigoRuta,
        ruta.FechaDespacho,
        ruta.ZonaDestino,
        ruta.EstadoRuta.ToCode(),
        ruta.Vehiculo?.ToDto(),
        repartidor is null
            ? null
            : new RepartidorDto(repartidor.Id, repartidor.Name, repartidor.Phone, repartidor.IsActive),
        ruta.PesoTotalAsignadoKg,
        ruta.VolumenTotalAsignadoM3,
        ruta.Ordenes.OrderBy(o => o.OrdenSecuencia).Select(o => o.ToDto()).ToList());

    private static string GenerarCodigoRuta(DateOnly fecha) =>
        $"RT-{fecha:yyyyMMdd}-{Guid.NewGuid():N}"[..22].ToUpperInvariant();

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? string.Empty;

    private static string NormalizarBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var resultado = value.Trim();
        var coma = resultado.IndexOf(',');
        if (coma >= 0 && resultado.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            resultado = resultado[(coma + 1)..];

        return resultado.Replace(" ", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
    }
}
