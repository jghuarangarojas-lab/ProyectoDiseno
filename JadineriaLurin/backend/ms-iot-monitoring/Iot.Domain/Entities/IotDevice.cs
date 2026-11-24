using System.Text.RegularExpressions;
using Iot.Domain.Enums;
using Iot.Domain.Exceptions;

namespace Iot.Domain.Entities;

/// <summary>
/// Agregado raíz que representa un microcontrolador ESP32 del vivero.
/// Conserva la API original (DeviceCode como clave natural) y añade la
/// identificación por GUID, sector, IP, voltaje y estado telemétrico exigida
/// por el modelo de monitoreo.
/// </summary>
public class IotDevice
{
    /// <summary>Umbral histórico usado por la alerta LOW_BATTERY.</summary>
    public const int LowBatteryThresholdPercentage = 15;

    /// <summary>Umbral de la especificación: Batería Baja cuando el nivel es &lt;= 20%.</summary>
    public const int LowBatteryAlertThresholdPercentage = 20;

    public const int MaxDeviceCodeLength = 64;
    public const int MaxMacAddressLength = 17;
    public const int MaxSectorAreaLength = 32;

    private static readonly Regex MacAddressPattern = new(
        "^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$",
        RegexOptions.Compiled);

    public Guid Id { get; private set; }
    public string DeviceCode { get; private set; } = string.Empty;
    public string MacAddress { get; private set; } = string.Empty;
    public string CurrentSectorArea { get; private set; } = string.Empty;
    public Guid SectorId { get; private set; }
    public string CodigoSector { get; private set; } = string.Empty;
    public string IpLocal { get; private set; } = string.Empty;
    public DeviceStatus Status { get; private set; }
    public ConnectionStatus EstadoConexion { get; private set; } = ConnectionStatus.Desconectado;
    public int BatteryPercentage { get; private set; }
    public decimal VoltajeBateria { get; private set; }
    public DateTime? LastSeenAtUtc { get; private set; }
    public DateTime? UltimaConexion => LastSeenAtUtc;
    public DateTime? LastIrrigationRequestedAtUtc { get; private set; }
    public bool Activo { get; private set; } = true;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public BotanicalThreshold? Threshold { get; private set; }

    private IotDevice()
    {
    }

    /// <summary>Fábrica original, conservada para los clientes existentes.</summary>
    public static IotDevice Create(
        string deviceCode,
        string macAddress,
        string currentSectorArea,
        DateTime utcNow)
    {
        return Create(deviceCode, macAddress, currentSectorArea, Guid.Empty, currentSectorArea, string.Empty, utcNow);
    }

    /// <summary>Fábrica completa con los datos del registro ESP32.</summary>
    public static IotDevice Create(
        string deviceCode,
        string macAddress,
        string currentSectorArea,
        Guid sectorId,
        string codigoSector,
        string ipLocal,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(deviceCode))
        {
            throw new IotDomainException("El código del dispositivo (DeviceCode) es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(macAddress) || !MacAddressPattern.IsMatch(macAddress.Trim()))
        {
            throw new IotDomainException(
                $"La dirección MAC '{macAddress}' no tiene un formato válido (XX:XX:XX:XX:XX:XX).");
        }

        if (string.IsNullOrWhiteSpace(currentSectorArea))
        {
            throw new IotDomainException("El sector actual (CurrentSectorArea) es obligatorio.");
        }

        return new IotDevice
        {
            Id = Guid.NewGuid(),
            DeviceCode = deviceCode.Trim(),
            MacAddress = macAddress.Trim().ToUpperInvariant(),
            CurrentSectorArea = currentSectorArea.Trim(),
            SectorId = sectorId,
            CodigoSector = string.IsNullOrWhiteSpace(codigoSector) ? currentSectorArea.Trim() : codigoSector.Trim(),
            IpLocal = ipLocal?.Trim() ?? string.Empty,
            Status = DeviceStatus.OFFLINE,
            EstadoConexion = ConnectionStatus.Desconectado,
            BatteryPercentage = 100,
            Activo = true,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };
    }

    public bool IsBatteryLow => BatteryPercentage <= LowBatteryAlertThresholdPercentage;

    public bool IsStaleAsOf(DateTime utcNow, TimeSpan maximumSilence)
    {
        if (Status == DeviceStatus.OFFLINE || LastSeenAtUtc is null)
        {
            return false;
        }

        return utcNow - LastSeenAtUtc.Value > maximumSilence;
    }

    /// <summary>
    /// Actualiza el estado telemétrico del nodo y determina la alerta de batería baja.
    /// </summary>
    public void ActualizarEstadoTelemetrico(int bateriaPorcentaje, decimal voltaje, string ipLocal)
    {
        if (bateriaPorcentaje is < 0 or > 100)
        {
            throw new IotDomainException(
                $"El porcentaje de batería ({bateriaPorcentaje}%) debe estar entre 0 y 100.");
        }

        if (voltaje < 0 || voltaje > 6)
        {
            throw new IotDomainException(
                $"El voltaje de batería ({voltaje}V) debe estar entre 0 y 6 V.");
        }

        BatteryPercentage = bateriaPorcentaje;
        VoltajeBateria = voltaje;
        IpLocal = ipLocal?.Trim() ?? IpLocal;
        LastSeenAtUtc = DateTime.UtcNow;
        Status = DeviceStatus.ONLINE;
        SyncConnectionStatus();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Watchdog de desconexión: transiciona a Desconectado cuando supera el umbral
    /// de silencio y devuelve <c>true</c> para que la capa de aplicación emita la alerta.
    /// </summary>
    public bool VerificarTimeoutConexion(TimeSpan umbralOffline)
    {
        if (LastSeenAtUtc is null)
        {
            return false;
        }

        if (DateTime.UtcNow - LastSeenAtUtc.Value <= umbralOffline)
        {
            return false;
        }

        if (EstadoConexion == ConnectionStatus.Desconectado && Status == DeviceStatus.OFFLINE)
        {
            return false;
        }

        Status = DeviceStatus.OFFLINE;
        EstadoConexion = ConnectionStatus.Desconectado;
        UpdatedAtUtc = DateTime.UtcNow;
        return true;
    }

    /// <summary>Habilita o deshabilita el nodo sensor.</summary>
    public bool ToggleActive()
    {
        Activo = !Activo;
        UpdatedAtUtc = DateTime.UtcNow;
        return Activo;
    }

    public void Relocate(string currentSectorArea, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(currentSectorArea))
        {
            throw new IotDomainException("El nuevo sector (CurrentSectorArea) es obligatorio.");
        }

        CurrentSectorArea = currentSectorArea.Trim();
        if (string.IsNullOrWhiteSpace(CodigoSector))
        {
            CodigoSector = CurrentSectorArea;
        }

        UpdatedAtUtc = utcNow;
    }

    public void ReportTelemetry(int batteryPercentage, DateTime utcNow)
    {
        if (batteryPercentage is < 0 or > 100)
        {
            throw new IotDomainException(
                $"El porcentaje de batería ({batteryPercentage}%) debe estar entre 0 y 100.");
        }

        BatteryPercentage = batteryPercentage;
        LastSeenAtUtc = utcNow;
        Status = DeviceStatus.ONLINE;
        SyncConnectionStatus();
        UpdatedAtUtc = utcNow;
    }

    public void MarkAsOffline(DateTime utcNow)
    {
        Status = DeviceStatus.OFFLINE;
        EstadoConexion = ConnectionStatus.Desconectado;
        UpdatedAtUtc = utcNow;
    }

    public void MarkIrrigationRequested(DateTime utcNow)
    {
        LastIrrigationRequestedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void AssignThreshold(BotanicalThreshold threshold, DateTime utcNow)
    {
        Threshold = threshold ?? throw new IotDomainException("El umbral botánico es obligatorio.");
        UpdatedAtUtc = utcNow;
    }

    private void SyncConnectionStatus()
    {
        EstadoConexion = BatteryPercentage <= LowBatteryAlertThresholdPercentage
            ? ConnectionStatus.BateriaBaja
            : ConnectionStatus.EnLinea;
    }
}
