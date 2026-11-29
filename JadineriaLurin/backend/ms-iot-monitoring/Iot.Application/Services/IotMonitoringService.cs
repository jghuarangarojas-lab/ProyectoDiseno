using Iot.Application.DTOs.Requests;
using Iot.Application.DTOs.Responses;
using Iot.Application.Exceptions;
using Iot.Application.Interfaces.External;
using Iot.Application.Interfaces.Realtime;
using Iot.Application.Interfaces.Repositories;
using Iot.Application.Interfaces.Services;
using Iot.Domain.Entities;
using Iot.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Iot.Application.Services;

/// <summary>
/// Orquesta el flujo completo de telemetría ESP32, la regla de 3 lecturas,
/// el watchdog de desconexión y las proyecciones del tablero.
/// </summary>
public sealed class IotMonitoringService : IIotMonitoringService
{
    private const int DefaultMinHumidity = 30;
    private const int DefaultMaxHumidity = 70;
    private const decimal DefaultTempAlertaMaxima = 30m;
    private const int MaxHistoryLimit = 500;

    private readonly IIotDeviceRepository _deviceRepository;
    private readonly ITelemetryRepository _telemetryRepository;
    private readonly IReglaUmbralSectorRepository _ruleRepository;
    private readonly IDeviceAlertRepository _alertRepository;
    private readonly IIrrigationTriggerClient _irrigationTrigger;
    private readonly IIrrigationSectorCatalog _sectorCatalog;
    private readonly IIotRealtimeNotifier _realtimeNotifier;
    private readonly IIotStateNotifier _legacyNotifier;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<IotMonitoringService> _logger;

    public IotMonitoringService(
        IIotDeviceRepository deviceRepository,
        ITelemetryRepository telemetryRepository,
        IReglaUmbralSectorRepository ruleRepository,
        IDeviceAlertRepository alertRepository,
        IIrrigationTriggerClient irrigationTrigger,
        IIrrigationSectorCatalog sectorCatalog,
        IIotRealtimeNotifier realtimeNotifier,
        IIotStateNotifier legacyNotifier,
        TimeProvider timeProvider,
        ILogger<IotMonitoringService> logger)
    {
        _deviceRepository = deviceRepository;
        _telemetryRepository = telemetryRepository;
        _ruleRepository = ruleRepository;
        _alertRepository = alertRepository;
        _irrigationTrigger = irrigationTrigger;
        _sectorCatalog = sectorCatalog;
        _realtimeNotifier = realtimeNotifier;
        _legacyNotifier = legacyNotifier;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DispositivoEsp32Dto>> GetDevicesAsync(
        string? sectorId,
        string? estado,
        CancellationToken cancellationToken = default)
    {
        var devices = await _deviceRepository.GetAllAsync(cancellationToken);
        var recent = await _telemetryRepository.GetRecentAsync(MaxHistoryLimit, cancellationToken);

        var latestByDevice = recent
            .GroupBy(record => record.DeviceCode)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(record => record.Timestamp).First());

        if (!string.IsNullOrWhiteSpace(sectorId))
        {
            var filter = sectorId.Trim();
            devices = devices
                .Where(device =>
                    string.Equals(device.SectorId.ToString(), filter, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(device.CodigoSector, filter, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(device.CurrentSectorArea, filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var filter = estado.Trim();
            devices = devices
                .Where(device =>
                    string.Equals(device.EstadoConexion.ToString(), filter, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(device.Status.ToString(), filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return devices
            .Select(device => DispositivoEsp32Dto.From(
                device,
                latestByDevice.TryGetValue(device.DeviceCode, out var record)
                    ? LecturaTelemetricaDto.From(record, device.CodigoSector)
                    : null))
            .ToList();
    }

    public async Task<DispositivoEsp32Dto> CreateDeviceAsync(
        CreateDispositivoDto dto,
        CancellationToken cancellationToken = default)
    {
        var mac = dto.MacAddress.Trim().ToUpperInvariant();

        if (await _deviceRepository.GetByMacAddressAsync(mac, cancellationToken) is not null)
        {
            throw new IotApplicationException($"Ya existe un nodo vinculado con la MAC {mac}.");
        }

        if (await _deviceRepository.GetByCodeAsync(dto.CodigoNodo.Trim(), cancellationToken) is not null)
        {
            throw new IotApplicationException($"Ya existe un nodo con código '{dto.CodigoNodo}'.");
        }

        // El código legible es la entrada del usuario; el GUID se resuelve contra
        // el catálogo de riego para no persistir identificadores inventados.
        var sectorId = dto.SectorId;
        var catalogSectorId = await _sectorCatalog.ResolveSectorIdAsync(dto.CodigoSector, cancellationToken);
        if (catalogSectorId.HasValue)
        {
            sectorId = catalogSectorId.Value;
        }
        else if (sectorId == Guid.Empty)
        {
            throw new IotApplicationException(
                $"No existe un sector de riego con el código '{dto.CodigoSector}'. Créalo en Riego antes de vincular el ESP32.");
        }

        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var device = IotDevice.Create(
            dto.CodigoNodo,
            mac,
            dto.CodigoSector,
            sectorId,
            dto.CodigoSector,
            dto.IpLocal,
            utcNow);

        await _deviceRepository.AddAsync(device, cancellationToken);
        await _deviceRepository.SaveChangesAsync(cancellationToken);
        await _legacyNotifier.NotifyDeviceUpdatedAsync(IotDeviceDto.From(device), cancellationToken);

        _logger.LogInformation(
            "Nodo ESP32 '{CodigoNodo}' vinculado al sector '{CodigoSector}' (MAC {MacAddress})",
            device.DeviceCode,
            device.CodigoSector,
            device.MacAddress);

        return DispositivoEsp32Dto.From(device);
    }

    public async Task<DispositivoEsp32Dto> ToggleActiveAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var devices = await _deviceRepository.GetAllAsync(cancellationToken);
        var device = devices.FirstOrDefault(item => item.Id == id)
            ?? throw new IotNotFoundException($"No existe ningún dispositivo IoT con id '{id}'.");

        var active = device.ToggleActive();
        await _deviceRepository.SaveChangesAsync(cancellationToken);
        await _legacyNotifier.NotifyDeviceUpdatedAsync(IotDeviceDto.From(device), cancellationToken);

        _logger.LogInformation(
            "Nodo '{CodigoNodo}' {Estado}",
            device.DeviceCode,
            active ? "habilitado" : "deshabilitado");

        return DispositivoEsp32Dto.From(device);
    }

    public async Task<IReadOnlyList<LecturaTelemetricaDto>> GetHistoryAsync(
        Guid? sectorId,
        DateTime? desde,
        DateTime? hasta,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedLimit = limit <= 0 ? 100 : Math.Min(limit, MaxHistoryLimit);
        var devices = await _deviceRepository.GetAllAsync(cancellationToken);
        var sectors = devices.ToDictionary(
            device => device.DeviceCode,
            device => device.CodigoSector,
            StringComparer.OrdinalIgnoreCase);

        var records = sectorId is null
            ? await _telemetryRepository.GetRecentAsync(normalizedLimit, cancellationToken)
            : await _telemetryRepository.GetBySectorAsync(sectorId.Value, desde, hasta, normalizedLimit, cancellationToken);

        if (sectorId is null && (desde is not null || hasta is not null))
        {
            records = records
                .Where(record => desde is null || record.Timestamp >= desde.Value)
                .Where(record => hasta is null || record.Timestamp <= hasta.Value)
                .ToList();
        }

        return records
            .OrderByDescending(record => record.Timestamp)
            .Select(record => LecturaTelemetricaDto.From(
                record,
                sectors.TryGetValue(record.DeviceCode, out var code) ? code : string.Empty))
            .ToList();
    }

    public async Task<IReadOnlyList<SectorTelemetrySummaryDto>> GetLatestBySectorAsync(
        CancellationToken cancellationToken = default)
    {
        var devices = await _deviceRepository.GetAllAsync(cancellationToken);
        var rules = await _ruleRepository.GetAllAsync(cancellationToken);
        var records = await _telemetryRepository.GetRecentAsync(MaxHistoryLimit, cancellationToken);

        var latestBySector = records
            .Where(record => record.SectorId != Guid.Empty)
            .GroupBy(record => record.SectorId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(record => record.Timestamp).First());

        var groups = devices.GroupBy(device =>
                device.SectorId != Guid.Empty
                    ? device.SectorId
                    : Guid.Empty)
            .ToList();

        var result = new List<SectorTelemetrySummaryDto>();

        foreach (var group in groups)
        {
            var sectorDevices = group.ToList();
            var codigoSector = sectorDevices.First().CodigoSector;
            var rule = rules.FirstOrDefault(item =>
                (group.Key != Guid.Empty && item.SectorId == group.Key) ||
                string.Equals(item.CodigoSector, codigoSector, StringComparison.OrdinalIgnoreCase));

            LecturaTelemetricaDto? latest = null;
            if (latestBySector.TryGetValue(group.Key, out var record))
            {
                latest = LecturaTelemetricaDto.From(record, codigoSector);
            }
            else
            {
                var fallback = records.FirstOrDefault(item =>
                    string.Equals(item.DeviceCode, sectorDevices.First().DeviceCode, StringComparison.OrdinalIgnoreCase));
                if (fallback is not null)
                {
                    latest = LecturaTelemetricaDto.From(fallback, codigoSector);
                }
            }

            var estado = sectorDevices.Any(device => device.EstadoConexion == ConnectionStatus.BateriaBaja)
                ? ConnectionStatus.BateriaBaja.ToString()
                : sectorDevices.Any(device => device.EstadoConexion == ConnectionStatus.EnLinea)
                    ? ConnectionStatus.EnLinea.ToString()
                    : ConnectionStatus.Desconectado.ToString();

            result.Add(new SectorTelemetrySummaryDto
            {
                SectorId = group.Key,
                CodigoSector = codigoSector,
                HumedadSuelo = latest?.HumedadSuelo ?? 0m,
                TemperaturaAire = latest?.TemperaturaAire ?? 0m,
                HumedadAire = latest?.HumedadAire ?? 0m,
                LecturasConsecutivas = rule?.LecturasConsecutivasBajoUmbral ?? 0,
                BateriaSensores = sectorDevices.Count == 0
                    ? 0
                    : (int)Math.Round(sectorDevices.Average(device => device.BatteryPercentage)),
                EstadoConexion = estado,
                UmbralHumedadMinima = rule?.UmbralHumedadMinima ?? DefaultMinHumidity
            });
        }

        return result.OrderBy(summary => summary.CodigoSector).ToList();
    }

    public async Task<IReadOnlyList<ReglaUmbralSectorDto>> GetThresholdsAsync(
        CancellationToken cancellationToken = default)
    {
        var rules = await _ruleRepository.GetAllAsync(cancellationToken);
        return rules.Select(ReglaUmbralSectorDto.From).ToList();
    }

    public async Task<ReglaUmbralSectorDto> UpdateThresholdAsync(
        Guid sectorId,
        UpdateUmbralSectorDto dto,
        CancellationToken cancellationToken = default)
    {
        var rule = await _ruleRepository.GetBySectorIdAsync(sectorId, cancellationToken)
            ?? throw new IotNotFoundException($"No existe una regla de umbrales para el sector '{sectorId}'.");

        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        rule.Update(
            dto.UmbralHumedadMinima,
            dto.UmbralHumedadMaxima,
            dto.TempAlertaMaxima,
            dto.RiegoAutomaticoHabilitado,
            utcNow);

        // Sincroniza el umbral botánico por dispositivo usado por la UI legacy.
        var devices = await _deviceRepository.GetByCodigoSectorAsync(rule.CodigoSector, cancellationToken);
        foreach (var device in devices)
        {
            var seconds = device.Threshold?.AutoIrrigationSeconds ?? 30;
            if (device.Threshold is null)
            {
                device.AssignThreshold(
                    BotanicalThreshold.Create(
                        device.DeviceCode,
                        (int)dto.UmbralHumedadMinima,
                        (int)dto.UmbralHumedadMaxima,
                        (double)Math.Min(dto.TempAlertaMaxima - 10m, 20m),
                        (double)dto.TempAlertaMaxima,
                        seconds,
                        utcNow),
                    utcNow);
            }
            else
            {
                device.Threshold.Update(
                    (int)dto.UmbralHumedadMinima,
                    (int)dto.UmbralHumedadMaxima,
                    (double)Math.Min(dto.TempAlertaMaxima - 10m, 20m),
                    (double)dto.TempAlertaMaxima,
                    seconds,
                    utcNow);
            }
        }

        await _ruleRepository.SaveChangesAsync(cancellationToken);
        return ReglaUmbralSectorDto.From(rule);
    }

    public async Task ProcessEsp32TelemetryAsync(
        Esp32TelemetryPayload payload,
        string? topicSectorCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(payload.MacAddress))
        {
            _logger.LogWarning("Telemetría ESP32 sin MAC address. Mensaje descartado.");
            return;
        }

        if (!TelemetryRecord.EsValida(
                payload.HumedadSuelo,
                payload.TemperaturaAire,
                payload.HumedadAire))
        {
            _logger.LogWarning(
                "Lectura corrupta descartada para MAC {MacAddress}: suelo {Suelo}%, aire {Aire}%, temp {Temp}°C",
                payload.MacAddress,
                payload.HumedadSuelo,
                payload.HumedadAire,
                payload.TemperaturaAire);
            return;
        }

        var mac = payload.MacAddress.Trim().ToUpperInvariant();
        var device = await _deviceRepository.GetByMacAddressAsync(mac, cancellationToken);

        if (device is null)
        {
            _logger.LogWarning("Telemetría ESP32 de MAC {MacAddress} sin nodo registrado. Mensaje descartado.", mac);
            return;
        }

        if (!device.Activo)
        {
            _logger.LogDebug("Nodo '{CodigoNodo}' deshabilitado. Telemetría ignorada.", device.DeviceCode);
            return;
        }

        var codigoSector = !string.IsNullOrWhiteSpace(payload.CodigoSector)
            ? payload.CodigoSector.Trim()
            : !string.IsNullOrWhiteSpace(topicSectorCode)
                ? topicSectorCode.Trim()
                : device.CodigoSector;

        var rule = await _ruleRepository.GetByCodigoSectorAsync(codigoSector, cancellationToken)
                   ?? await _ruleRepository.GetBySectorIdAsync(device.SectorId, cancellationToken);

        if (rule is null)
        {
            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            rule = ReglaUmbralSector.Create(
                device.SectorId,
                codigoSector,
                DefaultMinHumidity,
                DefaultMaxHumidity,
                DefaultTempAlertaMaxima,
                true,
                utcNow);
            await _ruleRepository.AddAsync(rule, cancellationToken);
        }

        var wasOffline = device.EstadoConexion == ConnectionStatus.Desconectado;
        device.ActualizarEstadoTelemetrico(
            payload.BateriaPorcentaje,
            payload.VoltajeBateria,
            payload.IpLocal);

        var record = TelemetryRecord.CreateForSector(
            device.DeviceCode,
            device.Id,
            rule.SectorId,
            payload.HumedadSuelo,
            payload.TemperaturaAire,
            payload.HumedadAire,
            payload.BateriaPorcentaje,
            (double)payload.VoltajeBateria,
            DateTime.UtcNow);

        await _telemetryRepository.AddAsync(record, cancellationToken);

        var evaluation = rule.EvaluarHumedad(record.HumedadSuelo);

        await _realtimeNotifier.ReceiveTelemetryUpdateAsync(
            LecturaTelemetricaDto.From(record, codigoSector),
            cancellationToken);
        await _legacyNotifier.NotifyTelemetryReceivedAsync(
            TelemetryRecordDto.From(record),
            cancellationToken);

        if (wasOffline)
        {
            await _legacyNotifier.NotifyDeviceUpdatedAsync(IotDeviceDto.From(device), cancellationToken);
        }

        if (device.BatteryPercentage <= IotDevice.LowBatteryAlertThresholdPercentage)
        {
            await RaiseLowBatteryAlertAsync(device, codigoSector, cancellationToken);
        }

        if (evaluation.DebeDispararRiego)
        {
            await TriggerIrrigationAsync(device, rule, record, evaluation, cancellationToken);
        }

        await _deviceRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Telemetría ESP32 procesada: {CodigoNodo} / {Sector} → suelo {Suelo}%, batería {Bateria}%, regla {Contador}/3",
            device.DeviceCode,
            codigoSector,
            record.HumedadSuelo,
            device.BatteryPercentage,
            evaluation.LecturasConsecutivas);
    }

    public async Task MarkOfflineAsync(
        IotDevice device,
        string reason,
        TimeSpan offlineThreshold,
        CancellationToken cancellationToken = default)
    {
        if (!device.VerificarTimeoutConexion(offlineThreshold))
        {
            return;
        }

        await _deviceRepository.SaveChangesAsync(cancellationToken);

        var alert = new SensorAlertDto
        {
            DispositivoId = device.Id,
            CodigoNodo = device.DeviceCode,
            CodigoSector = device.CodigoSector,
            Tipo = "Desconectado",
            Mensaje = $"El nodo {device.DeviceCode} dejó de reportar. {reason}",
            Timestamp = DateTime.UtcNow
        };

        await _realtimeNotifier.ReceiveSensorOfflineAlertAsync(alert, cancellationToken);
        await _legacyNotifier.NotifyDeviceUpdatedAsync(IotDeviceDto.From(device), cancellationToken);
        await RaiseLegacyAlertAsync(
            device,
            AlertIssueType.HARDWARE_DISCONNECTED,
            alert.Mensaje,
            cancellationToken);

        _logger.LogWarning("Watchdog: nodo '{CodigoNodo}' marcado como desconectado. {Reason}", device.DeviceCode, reason);
    }

    private async Task TriggerIrrigationAsync(
        IotDevice device,
        ReglaUmbralSector rule,
        TelemetryRecord record,
        ReglaEvaluacionResult evaluation,
        CancellationToken cancellationToken)
    {
        var order = new AutomaticIrrigationOrder(
            rule.SectorId,
            rule.CodigoSector,
            record.HumedadSuelo,
            ReglaUmbralSector.LecturasRequeridas);

        _logger.LogWarning(
            "Regla de 3 lecturas cumplida en sector {Sector}: humedad {Humedad}%",
            rule.CodigoSector,
            record.HumedadSuelo);

        AutomaticIrrigationResult result;
        try
        {
            result = await _irrigationTrigger.TriggerAutomaticAsync(order, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "No se pudo invocar ms-irrigation para el sector {Sector}", rule.CodigoSector);
            result = new AutomaticIrrigationResult(false, null, exception.Message);
        }

        if (result.Suppressed)
        {
            _logger.LogInformation(
                "Regla cumplida en {Sector} pero el riego automático está en gracia tras una detención manual. No se abre la válvula.",
                rule.CodigoSector);
            return;
        }

        if (result.Succeeded)
        {
            device.MarkIrrigationRequested(DateTime.UtcNow);
            await _realtimeNotifier.ReceiveThresholdTriggeredAsync(new TriggerEventDto
            {
                SectorId = rule.SectorId,
                CodigoSector = rule.CodigoSector,
                HumedadDetectada = record.HumedadSuelo,
                LecturasConsecutivas = ReglaUmbralSector.LecturasRequeridas,
                DisparadoEn = DateTime.UtcNow,
                OrdenRiegoId = result.OrdenRiegoId
            }, cancellationToken);
        }
        else
        {
            await RaiseLegacyAlertAsync(
                device,
                AlertIssueType.IRRIGATION_REQUEST_FAILED,
                $"La orden automática de riego fue rechazada: {result.Error}",
                cancellationToken);
        }
    }

    private async Task RaiseLowBatteryAlertAsync(
        IotDevice device,
        string codigoSector,
        CancellationToken cancellationToken)
    {
        await _realtimeNotifier.ReceiveLowBatteryAlertAsync(new SensorAlertDto
        {
            DispositivoId = device.Id,
            CodigoNodo = device.DeviceCode,
            CodigoSector = codigoSector,
            Tipo = "Batería Baja",
            Mensaje = $"El nodo {device.DeviceCode} tiene {device.BatteryPercentage}% de batería " +
                      $"({device.VoltajeBateria}V).",
            Timestamp = DateTime.UtcNow
        }, cancellationToken);

        await RaiseLegacyAlertAsync(
            device,
            AlertIssueType.LOW_BATTERY,
            $"Batería al {device.BatteryPercentage}% en el nodo {device.DeviceCode}.",
            cancellationToken);
    }

    private async Task RaiseLegacyAlertAsync(
        IotDevice device,
        AlertIssueType issueType,
        string message,
        CancellationToken cancellationToken)
    {
        if (await _alertRepository.ExistsUnresolvedAsync(device.DeviceCode, issueType, cancellationToken))
        {
            return;
        }

        var alert = DeviceAlert.Create(device.DeviceCode, issueType, message, DateTime.UtcNow);
        await _alertRepository.AddAsync(alert, cancellationToken);
        await _alertRepository.SaveChangesAsync(cancellationToken);
        await _legacyNotifier.NotifyAlertRaisedAsync(DeviceAlertDto.From(alert), cancellationToken);
    }
}
