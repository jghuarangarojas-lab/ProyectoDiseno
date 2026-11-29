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
    private const int MaxReintentosCierre = 3;

    /// <summary>
    /// Tras una detención manual o de emergencia se bloquean los riegos
    /// automáticos durante 5 minutos para que la regla de 3 lecturas no vuelva
    /// a abrir la válvula (típico cuando el sensor está en aire seco y lee 0%).
    /// El riego manual sigue disponible de inmediato.
    /// </summary>
    private static readonly TimeSpan GraciaDetencionManual = TimeSpan.FromMinutes(5);
    private const string EstadoOrdenSuprimida = "SuprimidaGraciaDetencion";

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

        // La gracia se cuenta desde que la persona pulsa Detener, incluso si no
        // había una orden activa. Así un sensor en aire seco no vuelve a abrir la
        // válvula a los segundos por la regla de 3 lecturas.
        sector.RegistrarDetencionManual(now);

        if (order is not null)
        {
            if (order.EstadoOrden == EstadoOrdenRiego.EnEjecucion && !order.SolicitudCierreEnviada)
            {
                sector.MarcarEsperandoCierre();
                order.MarcarCierreSolicitado(now);
                await PublishCloseAsync(order, sector, cancellationToken);
            }
            else if (order.EstadoOrden == EstadoOrdenRiego.PendienteAck)
            {
                // No se da la orden por terminada hasta recibir el ACK CLOSED:
                // la válvula puede estar abierta aunque no llegara el ACK OPEN.
                order.SolicitarCierreEmergencia(now, motivo);
                sector.SolicitarCierreEmergencia();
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
            var motivo = "Parada de emergencia: cierre inmediato de todas las válvulas.";
            orden.SolicitarCierreEmergencia(now, motivo);

            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
            if (sector is not null)
            {
                sector.RegistrarDetencionManual(now);
                sector.SolicitarCierreEmergencia();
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

        _logger.LogWarning("Parada de emergencia activada. Cierres solicitados: {Count}", ordenes.Count);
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
        // El ACK compite con el watchdog y con Stop/EmergencyStop: mismo gate que
        // las demás operaciones para evitar estados divididos.
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;

        // Sin correlación explícita un ACK tardío podría cerrar la orden equivocada.
        if (!ack.OrdenRiegoId.HasValue)
        {
            _logger.LogWarning(
                "ACK {ActionAck} ignorado: falta ordenRiegoId (sector {CodigoSector}, commandId {CommandId})",
                ack.ActionAck,
                ack.CodigoSector,
                ack.CommandId);
            return;
        }

        var orden = await _orderRepository.GetByIdAsync(ack.OrdenRiegoId.Value, cancellationToken);
        if (orden is null)
        {
            _logger.LogWarning(
                "ACK {ActionAck} ignorado: no existe la orden {OrdenRiegoId}",
                ack.ActionAck,
                ack.OrdenRiegoId.Value);
            return;
        }

        var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
        if (sector is null)
        {
            _logger.LogWarning(
                "ACK {ActionAck} ignorado: no existe el sector {SectorId} de la orden {OrdenRiegoId}",
                ack.ActionAck,
                orden.SectorId,
                orden.Id);
            return;
        }

        var actionAck = (ack.ActionAck ?? string.Empty).Trim().ToUpperInvariant();
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);

        // QoS 1 puede entregar el mismo ACK más de una vez. Se recuerda el estado
        // previo para no volver a emitir eventos SignalR si el ACK es duplicado.
        var estadoOrdenAntes = orden.EstadoOrden;
        var estadoSectorAntes = sector.Estado;
        var estadoBombaAntes = config.EstadoBomba;
        var ultimoApagadoAntes = config.UltimoApagado;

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
                else if (orden.EstadoOrden == EstadoOrdenRiego.PendienteAck)
                {
                    // Llegó CLOSE antes del OPEN: la válvula está cerrada, pero el
                    // riego nunca arrancó. No se confirma una apertura falsa.
                    orden.MarcarTimeoutAck(now, "ACK CLOSED recibido antes que ACK OPEN.");
                    sector.MarcarFalloHardware();
                }

                if (sector.EstaActivo)
                {
                    sector.ConfirmarCierreHardware();
                }

                await RegistrarCierreBombaAsync(config, now, eraActivo ? 1 : 0, cancellationToken);

                break;

            default:
                _logger.LogWarning("ACK con acción desconocida '{ActionAck}'", ack.ActionAck);
                return;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var huboCambioDeEstado =
            estadoOrdenAntes != orden.EstadoOrden ||
            estadoSectorAntes != sector.Estado ||
            estadoBombaAntes != config.EstadoBomba ||
            ultimoApagadoAntes != config.UltimoApagado;

        if (!huboCambioDeEstado)
        {
            _logger.LogDebug(
                "ACK {ActionAck} duplicado para la orden {OrdenId}: sin cambio de estado; se omiten notificaciones.",
                actionAck,
                orden.Id);
            return;
        }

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

    public async Task ReconcileOnStartupAsync(CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var ordenes = new List<OrdenRiego>();
        ordenes.AddRange(await _orderRepository.ListPendingAsync(cancellationToken));
        ordenes.AddRange(await _orderRepository.ListExecutingAsync(cancellationToken));

        var reconciliadas = 0;
        foreach (var orden in ordenes)
        {
            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
            if (sector is null || !sector.EstaActivo)
            {
                continue;
            }

            var motivo = "Reconciliación tras reinicio: cierre preventivo de válvula huérfana.";
            orden.SolicitarCierreEmergencia(now, motivo);
            sector.SolicitarCierreEmergencia();
            await PublishCloseAsync(orden, sector, cancellationToken, force: true);
            await SafeNotifyPumpAlertAsync(new PumpAlertDto
            {
                TipoAlerta = "RECONCILIACION_ARRANQUE",
                Motivo = motivo,
                SectorId = sector.Id,
                CodigoSector = sector.CodigoSector,
                FechaUtc = now
            }, cancellationToken);
            reconciliadas++;
        }

        if (reconciliadas > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogWarning(
                "Reconciliación de arranque: CLOSE enviado para {Count} orden(es) activa(s)",
                reconciliadas);
        }
    }

    public async Task RunScheduledChecksAsync(CancellationToken cancellationToken = default)
    {
        using var gate = await _gate.AcquireAsync(cancellationToken);

        var now = UtcNow;
        var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
        config.RefrescarEstado(now, await _sectorRepository.CountActiveAsync(cancellationToken));
        var huboCambios = false;
        // Los cambios de estado aún no están en BD: CountActiveAsync los vería como
        // activos. Se descuentan del total para no reactivar la bomba por error.
        var sectoresDesactivados = 0;

        foreach (var orden in await _orderRepository.ListPendingAsync(cancellationToken))
        {
            var transcurrido = (now - orden.FechaSolicitud).TotalSeconds;
            if (transcurrido < config.TimeoutAckSegundos)
            {
                continue;
            }

            orden.MarcarTimeoutAck(now, $"Timeout de ACK después de {config.TimeoutAckSegundos} segundos.");
            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);
            var eraActivo = sector is not null && sector.EstaActivo;
            if (sector is not null && eraActivo)
            {
                sector.MarcarFalloHardware();
                sectoresDesactivados++;
                await PublishCloseAsync(orden, sector, cancellationToken, force: true);
                await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);
            }

            await RegistrarCierreBombaAsync(config, now, eraActivo ? 1 : 0, cancellationToken);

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
            var sector = await _sectorRepository.GetByIdAsync(orden.SectorId, cancellationToken);

            if (orden.SolicitudCierreEnviada)
            {
                // El watchdog es el único productor de reintentos de CLOSE.
                if (sector is null || !sector.EstaActivo)
                {
                    continue;
                }

                if (orden.ReintentarCierre(now, config.TimeoutAckSegundos, MaxReintentosCierre))
                {
                    await PublishCloseAsync(orden, sector, cancellationToken);
                    _logger.LogWarning(
                        "Reenvío de CLOSE para la orden {OrdenId} (intento {Intento}/{Maximo})",
                        orden.Id, orden.IntentosCierre, MaxReintentosCierre);
                    huboCambios = true;
                    continue;
                }

                if (orden.AgotoReintentosCierre(MaxReintentosCierre))
                {
                    orden.MarcarFalloCierre(now, $"Sin ACK CLOSED tras {MaxReintentosCierre} reintentos.");
                    sector.MarcarFalloHardware();
                    sectoresDesactivados++;
                    await RegistrarCierreBombaAsync(config, now, 1, cancellationToken);
                    await SafeNotifyPumpAlertAsync(new PumpAlertDto
                    {
                        TipoAlerta = "TIMEOUT_ACK_CIERRE",
                        Motivo = "No se recibió ACK CLOSED tras agotar los reintentos.",
                        SectorId = orden.SectorId,
                        CodigoSector = orden.CodigoSector,
                        FechaUtc = now
                    }, cancellationToken);
                    huboCambios = true;
                }

                continue;
            }

            if (sector is null || sector.FechaFinProgramadaActual is null)
            {
                continue;
            }

            if (now < sector.FechaFinProgramadaActual.Value)
            {
                continue;
            }

            sector.MarcarEsperandoCierre();
            orden.MarcarCierreSolicitado(now);
            await PublishCloseAsync(orden, sector, cancellationToken);
            await SafeNotifyCountdownAsync(MapCountdown(sector, orden, now), cancellationToken);
            huboCambios = true;
        }

        if (huboCambios)
        {
            config.RefrescarEstado(
                now,
                Math.Max(0, await _sectorRepository.CountActiveAsync(cancellationToken) - sectoresDesactivados));
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Registra el apagado de la bomba descontando los sectores que acaban de
    /// desactivarse en memoria (SaveChanges todavía no los persistió).
    /// </summary>
    private async Task RegistrarCierreBombaAsync(
        ConfiguracionBomba config,
        DateTime now,
        int sectoresDesactivadosEnMemoria,
        CancellationToken cancellationToken)
    {
        var activasDespues = Math.Max(
            0,
            await _sectorRepository.CountActiveAsync(cancellationToken) - sectoresDesactivadosEnMemoria);

        if (activasDespues == 0)
        {
            config.RegistrarCierre(now, activasDespues);
        }
        else
        {
            config.RefrescarEstado(now, activasDespues);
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

        if (origen == OrigenOrden.AutomaticoIoT &&
            sector.EstaEnGraciaDetencionManual(now, GraciaDetencionManual))
        {
            var segundosGracia = sector.SegundosRestantesGraciaDetencionManual(now, GraciaDetencionManual);
            _logger.LogInformation(
                "Riego automático suprimido en {CodigoSector}: faltan {Segundos}s de gracia tras la detención manual",
                sector.CodigoSector,
                segundosGracia);

            return new OrderRequestResultDto
            {
                Id = Guid.Empty,
                SectorId = sector.Id,
                CodigoSector = sector.CodigoSector,
                EstadoSector = sector.Estado.ToString(),
                EstadoOrden = EstadoOrdenSuprimida,
                SegundosRestantes = segundosGracia,
                Origen = origen.ToString()
            };
        }

        // SELECT … FOR UPDATE sobre la bomba serializa la reserva de capacidad
        // entre réplicas; el gate local evita además carreras intra-proceso.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        var config = await _pumpRepository.GetLockedOrCreateAsync(cancellationToken);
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
        await transaction.CommitAsync(cancellationToken);

        try
        {
            await _valvePublisher.PublishOpenAsync(new ValveCommandMessage(
                orden.Id,
                sector.CodigoSector,
                "OPEN",
                duracion,
                now,
                Guid.NewGuid(),
                origen.ToString()), cancellationToken);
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
        var now = UtcNow;
        try
        {
            await _valvePublisher.PublishCloseAsync(new ValveCommandMessage(
                orden.Id,
                sector.CodigoSector,
                "CLOSE",
                null,
                now,
                Guid.NewGuid()), cancellationToken);
        }
        catch (Exception exception)
        {
            // Persistir la intención fallida permite al watchdog reenviar CLOSE
            // en el siguiente ciclo en vez de perder el apagado para siempre.
            var config = await _pumpRepository.GetOrCreateAsync(cancellationToken);
            orden.RegistrarFalloPublicacionCierre(now, config.TimeoutAckSegundos);

            await SafeNotifyPumpAlertAsync(new PumpAlertDto
            {
                TipoAlerta = "FALLO_PUBLICACION_MQTT_CIERRE",
                Motivo = $"No se pudo enviar CLOSE ({exception.Message}). Se reintentará automáticamente.",
                SectorId = sector.Id,
                CodigoSector = sector.CodigoSector,
                FechaUtc = now
            }, cancellationToken);

            _logger.LogError(
                exception,
                "No se pudo publicar el comando CLOSE de {CodigoSector} (forzado={Force})",
                sector.CodigoSector,
                force);
        }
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
