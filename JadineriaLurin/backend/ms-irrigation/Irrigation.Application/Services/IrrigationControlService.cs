using Irrigation.Application.DTOs.Requests;
using Irrigation.Application.DTOs.Responses;
using Irrigation.Application.Exceptions;
using Irrigation.Application.Interfaces.Messaging;
using Irrigation.Application.Interfaces.Realtime;
using Irrigation.Application.Interfaces.Repositories;
using Irrigation.Application.Interfaces.Services;
using Irrigation.Application.Messaging;
using Irrigation.Domain.Entities;
using Irrigation.Domain.Enums;
using Irrigation.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Irrigation.Application.Services;

public sealed class IrrigationControlService : IIrrigationControlService
{
    private const int MaxOrderHistoryLimit = 200;
    private const int DefaultOrderHistoryLimit = 50;

    private readonly IPumpConfigRepository _pumpRepository;
    private readonly ISectorRiegoRepository _sectorRepository;
    private readonly IOrdenRiegoRepository _orderRepository;
    private readonly IIrrigationUnitOfWork _unitOfWork;
    private readonly IValveCommandPublisher _valvePublisher;
    private readonly IIrrigationRealtimeNotifier _notifier;
    private readonly IIrrigationOperationGate _gate;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<IrrigationControlService> _logger;

    public IrrigationControlService(
        IPumpConfigRepository pumpRepository,
        ISectorRiegoRepository sectorRepository,
        IOrdenRiegoRepository orderRepository,
        IIrrigationUnitOfWork unitOfWork,
        IValveCommandPublisher valvePublisher,
        IIrrigationRealtimeNotifier notifier,
        IIrrigationOperationGate gate,
        TimeProvider timeProvider,
        ILogger<IrrigationControlService> logger)
    {
        _pumpRepository = pumpRepository;
        _sectorRepository = sectorRepository;
        _orderRepository = orderRepository;
        _unitOfWork = unitOfWork;
        _valvePublisher = valvePublisher;
        _notifier = notifier;
        _gate = gate;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SectorRiegoDto>> GetSectorsAsync(CancellationToken cancellationToken = default)
    {
        var now = UtcNow;
        var sectors = await _sectorRepository.ListAllAsync(cancellationToken);
        var result = new List<SectorRiegoDto>(sectors.Count);

        foreach (var sector in sectors)
        {
            var order = await _orderRepository.GetLastActiveBySectorAsync(sector.Id, cancellationToken);
            result.Add(MapSector(sector, order, now));
        }

        return result;
    }

    public async Task<SectorRiegoDto> CreateSectorAsync(CreateSectorRiegoDto dto, CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var codigo = dto.CodigoSector.Trim().ToUpperInvariant();
        if (await _sectorRepository.GetByCodigoAsync(codigo, cancellationToken) is not null)
        {
            throw new IrrigationApplicationException($"Ya existe un sector con el código '{codigo}'.");
        }

        var sector = SectorRiego.Create(codigo, dto.NombreSector, dto.DuracionDefectoSegundos);
        await _sectorRepository.AddAsync(sector, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Sector de riego {CodigoSector} registrado", sector.CodigoSector);
        return MapSector(sector, null, UtcNow);
    }

    public Task<OrderRequestResultDto> TriggerAutomaticAsync(
        TriggerAutoIrrigationDto dto,
        CancellationToken cancellationToken = default)
    {
        return StartOrderAsync(
            dto.SectorId,
            dto.CodigoSector,
            OrigenOrden.AutomaticoIoT,
            usuarioId: null,
            dto.HumedadDetectada,
            dto.DuracionSegundos,
            cancellationToken);
    }

    public Task<OrderRequestResultDto> TriggerManualAsync(
        TriggerManualIrrigationDto dto,
        Guid? usuarioId,
        CancellationToken cancellationToken = default)
    {
        return StartOrderAsync(
            dto.SectorId,
            codigoSector: null,
            OrigenOrden.ManualUsuario,
            usuarioId,
            humedadInicial: null,
            dto.DuracionSegundos,
            cancellationToken);
    }

    public async Task StopSectorAsync(Guid sectorId, string motivo, CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var sector = await GetRequiredSectorAsync(sectorId, cancellationToken);
        var order = await _orderRepository.GetLastActiveBySectorAsync(sectorId, cancellationToken);

        if (order is not null)
        {
            if (order.EstadoOrden == EstadoOrdenRiego.EnEjecucion && !order.SolicitudCierreEnviada)
            {
                sector.MarcarEsperandoCierre();
                order.MarcarCierreSolicitado();
                await PublishCloseAsync(order, sector, cancellationToken);
            }
            else if (order.EstadoOrden == EstadoOrdenRiego.PendienteAck)
            {
                order.CancelarPorEmergencia(now, motivo);
                sector.CancelarPorEmergencia();
                await PublishCloseAsync(order, sector, cancellationToken, force: true);
            }
        }

        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        config.RefrescarEstado(now, await _sectorRepository.CountActiveAsync(cancellationToken));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await SafeNotifyCountdownAsync(MapCountdown(sector, order, now), cancellationToken);
        _logger.LogInformation("Detención solicitada para el sector {CodigoSector}", sector.CodigoSector);
    }

    public async Task ToggleMaintenanceLockAsync(Guid sectorId, bool bloquear, CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var sector = await GetRequiredSectorAsync(sectorId, cancellationToken);
        sector.EstablecerBloqueoMantenimiento(bloquear);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Bloqueo de mantenimiento {Estado} para el sector {CodigoSector}",
            bloquear ? "activado" : "desactivado",
            sector.CodigoSector);
    }

    public async Task<PumpStatusDto> GetPumpAsync(CancellationToken cancellationToken = default)
    {
        var now = UtcNow;
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        var activas = await _sectorRepository.CountActiveAsync(cancellationToken);
        config.RefrescarEstado(now, activas);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapPump(config, activas, now);
    }

    public async Task<PumpStatusDto> UpdatePumpConfigAsync(PumpConfigUpdateDto dto, CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        config.Actualizar(
            dto.MaxValvulasSimultaneas,
            dto.TiempoEnfriamientoMinutos,
            dto.MaxDuracionContinuaSegundos,
            dto.TimeoutAckSegundos);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Configuración de protección actualizada: maxVálvulas={Max}, enfriamiento={Enfriamiento}min, máxContinuo={MaxContinuo}s",
            config.MaxValvulasSimultaneas,
            config.TiempoEnfriamientoMinutos,
            config.MaxDuracionContinuaSegundos);

        return MapPump(config, await _sectorRepository.CountActiveAsync(cancellationToken), UtcNow);
    }

    public async Task EmergencyStopAsync(CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        config.ActivarParadaEmergencia();

        var ordenes = new List<OrdenRiego>();
        ordenes.AddRange(await _orderRepository.ListPendingAsync(cancellationToken));
        ordenes.AddRange(await _orderRepository.ListExecutingAsync(cancellationToken));

        foreach (var orden in ordenes)
        {
            orden.CancelarPorEmergencia(now, "Parada de emergencia: cierre inmediato de todas las válvulas.");

            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
            if (sector is not null)
            {
                sector.CancelarPorEmergencia();
                await PublishCloseAsync(orden, sector, cancellationToken, force: true);
                await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await SafeNotifyPumpAlertAsync(new PumpAlertDto
        {
            TipoAlerta = "PARADA_EMERGENCIA",
            Motivo = "Parada de emergencia activada. Todas las válvulas fueron cerradas.",
            FechaUtc = now
        }, cancellationToken);

        _logger.LogWarning("Parada de emergencia activada. Órdenes canceladas: {Count}", ordenes.Count);
    }

    public async Task ResetEmergencyAsync(CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        config.ReiniciarParadaEmergencia(now, await _sectorRepository.CountActiveAsync(cancellationToken));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Parada de emergencia restablecida");
    }

    public async Task<IReadOnlyList<OrdenRiegoDto>> GetOrdersAsync(
        Guid? sectorId,
        string? origen,
        string? estado,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var effectiveLimit = limit <= 0 ? DefaultOrderHistoryLimit : Math.Min(limit, MaxOrderHistoryLimit);
        var ordenes = await _orderRepository.ListAsync(sectorId, origen, estado, effectiveLimit, cancellationToken);
        return ordenes.Select(MapOrder).ToList();
    }

    public async Task HandleValveAckAsync(ValveAckMessage ack, CancellationToken cancellationToken = default)
    {
        var now = UtcNow;
        var sector = await ResolveSectorAsync(ack, cancellationToken);
        if (sector is null)
        {
            _logger.LogWarning(
                "ACK {ActionAck} ignorado: no se encontró el sector {CodigoSector}",
                ack.ActionAck,
                ack.CodigoSector);
            return;
        }

        var orden = ack.OrdenRiegoId.HasValue
            ? await _orderRepository.GetByIdAsync(ack.OrdenRiegoId.Value, cancellationToken)
            : await _orderRepository.GetLastActiveBySectorAsync(sector.Id, cancellationToken);

        if (orden is null)
        {
            _logger.LogWarning(
                "ACK {ActionAck} ignorado: no se encontró orden activa para {CodigoSector}",
                ack.ActionAck,
                sector.CodigoSector);
            return;
        }

        var actionAck = (ack.ActionAck ?? string.Empty).Trim().ToUpperInvariant();
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);

        switch (actionAck)
        {
            case "OPENED":
                if (orden.EstadoOrden == EstadoOrdenRiego.PendienteAck)
                {
                    orden.ConfirmarApertura(now);
                    sector.ConfirmarAperturaHardware(now);
                    config.RegistrarApertura();
                }

                break;

            case "CLOSED":
                var eraActivo = sector.EstaActivo;
                if (orden.EstadoOrden == EstadoOrdenRiego.EnEjecucion)
                {
                    orden.ConfirmarCierre(now);
                }

                if (sector.EstaActivo)
                {
                    sector.ConfirmarCierreHardware();
                }

                var activasDespues = Math.Max(0, await _sectorRepository.CountActiveAsync(cancellationToken) - (eraActivo ? 1 : 0));
                if (activasDespues == 0)
                {
                    config.RegistrarCierre(now, activasDespues);
                }
                else
                {
                    config.RefrescarEstado(now, activasDespues);
                }

                break;

            default:
                _logger.LogWarning("ACK con acción desconocida '{ActionAck}'", ack.ActionAck);
                return;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await SafeNotifyHardwareAckAsync(new HardwareAckEventDto
        {
            OrdenRiegoId = orden.Id,
            SectorId = sector.Id,
            CodigoSector = sector.CodigoSector,
            ActionAck = actionAck,
            RelayState = ack.RelayState,
            EstadoSector = sector.Estado.ToString(),
            SegundosRestantes = sector.ObtenerSegundosRestantes(now),
            ReceivedAtUtc = now
        }, cancellationToken);

        await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);
    }

    public async Task RunScheduledChecksAsync(CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        config.RefrescarEstado(now, await _sectorRepository.CountActiveAsync(cancellationToken));
        var huboCambios = false;

        foreach (var orden in await _orderRepository.ListPendingAsync(cancellationToken))
        {
            var transcurrido = (now - orden.FechaSolicitud).TotalSeconds;
            if (transcurrido < config.TimeoutAckSegundos)
            {
                continue;
            }

            orden.MarcarTimeoutAck(now, $"Timeout de ACK después de {config.TimeoutAckSegundos} segundos.");
            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
            if (sector is not null && sector.EstaActivo)
            {
                sector.MarcarFalloHardware();
                await PublishCloseAsync(orden, sector, cancellationToken, force: true);
                await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);
            }

            huboCambios = true;
            await SafeNotifyPumpAlertAsync(new PumpAlertDto
            {
                TipoAlerta = "TIMEOUT_ACK",
                Motivo = $"No se recibió ACK de hardware para el sector {orden.CodigoSector} en {config.TimeoutAckSegundos}s.",
                SectorId = orden.SectorId,
                CodigoSector = orden.CodigoSector,
                FechaUtc = now
            }, cancellationToken);

            _logger.LogWarning("Timeout de ACK para la orden {OrdenId} ({CodigoSector})", orden.Id, orden.CodigoSector);
        }

        foreach (var orden in await _orderRepository.ListExecutingAsync(cancellationToken))
        {
            if (orden.SolicitudCierreEnviada)
            {
                continue;
            }

            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
            if (sector is null || sector.FechaFinProgramadaActual is null)
            {
                continue;
            }

            if (now < sector.FechaFinProgramadaActual.Value)
            {
                continue;
            }

            sector.MarcarEsperandoCierre();
            orden.MarcarCierreSolicitado();
            await PublishCloseAsync(orden, sector, cancellationToken);
            await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);
            huboCambios = true;
        }

        if (huboCambios)
        {
            config.RefrescarEstado(now, await _sectorRepository.CountActiveAsync(cancellationToken));
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    private async Task<OrderRequestResultDto> StartOrderAsync(
        Guid sectorId,
        string? codigoSector,
        OrigenOrden origen,
        Guid? usuarioId,
        decimal? humedadInicial,
        int? duracionSolicitada,
        CancellationToken cancellationToken)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var sector = sectorId != Guid.Empty
            ? await _sectorRepository.GetByIdAsync(sectorId, cancellationToken)
            : null;

        sector ??= !string.IsNullOrWhiteSpace(codigoSector)
            ? await _sectorRepository.GetByCodigoAsync(codigoSector, cancellationToken)
            : null;

        if (sector is null && !string.IsNullOrWhiteSpace(codigoSector))
        {
            // ms-iot conoce el código del sector aunque todavía no esté registrado aquí.
            sector = SectorRiego.Create(codigoSector, $"Sector {codigoSector}", 300);
            await _sectorRepository.AddAsync(sector, cancellationToken);
        }

        if (sector is null)
        {
            throw new IrrigationNotFoundException(
                $"No existe el sector de riego '{(sectorId != Guid.Empty ? sectorId.ToString() : codigoSector)}'.");
        }

        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        var activas = await _sectorRepository.CountActiveAsync(cancellationToken);
        config.RefrescarEstado(now, activas);

        var duracion = duracionSolicitada ?? sector.DuracionDefectoSegundos;
        var motivoBloqueo = config.ObtenerMotivoBloqueo(duracion, activas, now);

        if (motivoBloqueo is not null)
        {
            await SafeNotifyPumpAlertAsync(new PumpAlertDto
            {
                TipoAlerta = ObtenerTipoAlerta(config, activas, duracion, now),
                Motivo = motivoBloqueo,
                SectorId = sector.Id,
                CodigoSector = sector.CodigoSector,
                FechaUtc = now
            }, cancellationToken);

            throw new PumpProtectionException(motivoBloqueo);
        }

        sector.IniciarSolicitudRiego(duracion, config.MaxDuracionContinuaSegundos);

        var orden = OrdenRiego.Create(
            sector.Id,
            sector.CodigoSector,
            origen,
            usuarioId,
            humedadInicial,
            duracion,
            now);

        await _orderRepository.AddAsync(orden, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await _valvePublisher.PublishOpenAsync(new ValveCommandMessage(
                orden.Id,
                sector.CodigoSector,
                "OPEN",
                duracion,
                now), cancellationToken);
        }
        catch (Exception exception)
        {
            orden.FallarPublicacion(now, exception.Message);
            sector.MarcarFalloHardware();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await SafeNotifyPumpAlertAsync(new PumpAlertDto
            {
                TipoAlerta = "FALLO_PUBLICACION_MQTT",
                Motivo = $"No se pudo enviar el comando OPEN: {exception.Message}",
                SectorId = sector.Id,
                CodigoSector = sector.CodigoSector,
                FechaUtc = now
            }, cancellationToken);

            throw new IrrigationApplicationException(
                "La orden se registró pero no se pudo publicar el comando MQTT.",
                exception);
        }

        await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);

        _logger.LogInformation(
            "Orden {OrdenId} publicada para {CodigoSector} ({Origen}, {Duracion}s)",
            orden.Id,
            sector.CodigoSector,
            origen,
            duracion);

        return new OrderRequestResultDto
        {
            Id = orden.Id,
            SectorId = sector.Id,
            CodigoSector = sector.CodigoSector,
            EstadoSector = sector.Estado.ToString(),
            EstadoOrden = orden.EstadoOrden.ToString(),
            SegundosRestantes = duracion,
            Origen = origen.ToString()
        };
    }

    private async Task PublishCloseAsync(
        OrdenRiego orden,
        SectorRiego sector,
        CancellationToken cancellationToken,
        bool force = false)
    {
        try
        {
            await _valvePublisher.PublishCloseAsync(new ValveCommandMessage(
                orden.Id,
                sector.CodigoSector,
                "CLOSE",
                null,
                UtcNow), cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "No se pudo publicar el comando CLOSE de {CodigoSector} (forzado={Force})",
                sector.CodigoSector,
                force);
        }
    }

    private async Task<SectorRiego?> ResolveSectorAsync(ValveAckMessage ack, CancellationToken cancellationToken)
    {
        if (ack.OrdenRiegoId.HasValue)
        {
            var orden = await _orderRepository.GetByIdAsync(ack.OrdenRiegoId.Value, cancellationToken);
            if (orden is null)
            {
                return null;
            }

            return await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(ack.CodigoSector))
        {
            return null;
        }

        return await _sectorRepository.GetByCodigoAsync(ack.CodigoSector, cancellationToken);
    }

    private async Task<SectorRiego> GetRequiredSectorAsync(Guid sectorId, CancellationToken cancellationToken)
    {
        return await _sectorRepository.GetByIdAsync(sectorId, cancellationToken)
            ?? throw new IrrigationNotFoundException($"No existe el sector de riego con id '{sectorId}'.");
    }

    private static string ObtenerTipoAlerta(ConfiguracionBomba config, int activas, int duracion, DateTime now)
    {
        if (config.EstadoBomba == EstadoBomba.ParadaEmergencia)
        {
            return "PARADA_EMERGENCIA";
        }

        if (activas >= config.MaxValvulasSimultaneas)
        {
            return "LIMITE_VALVULAS";
        }

        if (config.CalcularSegundosEnfriamientoRestantes(now) > 0)
        {
            return "ENFRIAMIENTO";
        }

        return duracion > config.MaxDuracionContinuaSegundos ? "DURACION_MAXIMA" : "PROTECCION_BOMBA";
    }

    private static SectorRiegoDto MapSector(SectorRiego sector, OrdenRiego? orden, DateTime now)
    {
        return new SectorRiegoDto
        {
            Id = sector.Id,
            CodigoSector = sector.CodigoSector,
            NombreSector = sector.NombreSector,
            DuracionDefectoSegundos = sector.DuracionDefectoSegundos,
            Estado = sector.Estado.ToString(),
            FechaInicioRiegoActual = sector.FechaInicioRiegoActual,
            FechaFinProgramadaActual = sector.FechaFinProgramadaActual,
            SegundosRestantes = sector.ObtenerSegundosRestantes(now),
            BloqueadoManual = sector.BloqueadoPorMantenimiento,
            OrdenActualId = orden?.Id,
            OrigenActual = orden?.Origen.ToString(),
            AckAperturaRecibido = orden?.AckAperturaRecibido ?? false
        };
    }

    private static SectorCountdownDto MapCountdown(SectorRiego sector, OrdenRiego? orden, DateTime now)
    {
        return new SectorCountdownDto
        {
            SectorId = sector.Id,
            CodigoSector = sector.CodigoSector,
            Estado = sector.Estado.ToString(),
            SegundosRestantes = sector.ObtenerSegundosRestantes(now),
            TotalSegundos = orden?.DuracionSolicitadaSegundos ?? sector.DuracionDefectoSegundos,
            Origen = orden?.Origen.ToString() ?? string.Empty,
            OrdenRiegoId = orden?.Id ?? Guid.Empty,
            FechaFinProgramadaActual = sector.FechaFinProgramadaActual
        };
    }

    private static PumpStatusDto MapPump(ConfiguracionBomba config, int activas, DateTime now)
    {
        var motivo = config.ObtenerMotivoBloqueo(1, activas, now);
        return new PumpStatusDto
        {
            Id = config.Id,
            NombreBomba = config.NombreBomba,
            EstadoBomba = config.EstadoBomba.ToString(),
            MaxValvulasSimultaneas = config.MaxValvulasSimultaneas,
            TiempoEnfriamientoMinutos = config.TiempoEnfriamientoMinutos,
            MaxDuracionContinuaSegundos = config.MaxDuracionContinuaSegundos,
            TimeoutAckSegundos = config.TimeoutAckSegundos,
            UltimoApagado = config.UltimoApagado,
            ValvulasActivas = activas,
            SegundosEnfriamientoRestantes = config.CalcularSegundosEnfriamientoRestantes(now),
            PuedeRegar = motivo is null
        };
    }

    private static OrdenRiegoDto MapOrder(OrdenRiego orden)
    {
        return new OrdenRiegoDto
        {
            Id = orden.Id,
            SectorId = orden.SectorId,
            CodigoSector = orden.CodigoSector,
            Origen = orden.Origen.ToString(),
            UsuarioId = orden.UsuarioId,
            HumedadInicial = orden.HumedadInicial,
            DuracionSolicitadaSegundos = orden.DuracionSolicitadaSegundos,
            DuracionRealSegundos = orden.ObtenerDuracionRealSegundos(),
            FechaSolicitud = orden.FechaSolicitud,
            FechaInicioReal = orden.FechaInicioReal,
            FechaFinReal = orden.FechaFinReal,
            EstadoOrden = orden.EstadoOrden.ToString(),
            AckAperturaRecibido = orden.AckAperturaRecibido,
            AckCierreRecibido = orden.AckCierreRecibido,
            MotivoCancelacion = orden.MotivoCancelacion
        };
    }

    private async Task SafeNotifyCountdownAsync(SectorCountdownDto dto, CancellationToken cancellationToken)
    {
        try
        {
            await _notifier.NotifyCountdownAsync(dto, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "No se pudo notificar el cronómetro de {CodigoSector}", dto.CodigoSector);
        }
    }

    private async Task SafeNotifyPumpAlertAsync(PumpAlertDto dto, CancellationToken cancellationToken)
    {
        try
        {
            await _notifier.NotifyPumpProtectionAlertAsync(dto, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "No se pudo notificar la alerta de protección de bomba");
        }
    }

    private async Task SafeNotifyHardwareAckAsync(HardwareAckEventDto dto, CancellationToken cancellationToken)
    {
        try
        {
            await _notifier.NotifyHardwareAckAsync(dto, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "No se pudo notificar el ACK de hardware de la orden {OrdenId}", dto.OrdenRiegoId);
        }
    }
}
