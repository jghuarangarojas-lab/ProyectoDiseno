using Iot.Domain.Exceptions;

namespace Iot.Domain.Entities;

/// <summary>
/// Lectura telemétrica persistida en <c>iot.telemetry_records</c>.
/// Conserva las propiedades originales y añade los campos del payload ESP32
/// (humedad ambiental, batería, dispositivo y sector).
/// </summary>
public class TelemetryRecord
{
    public const int MinHumidityPercentage = 0;
    public const int MaxHumidityPercentage = 100;
    public const double MinTemperatureCelsius = -10d;
    public const double MaxTemperatureCelsius = 65d;

    /// <summary>Valor centinela usado por algunas sondas cuando falla la lectura.</summary>
    public const double InvalidSensorReading = -999d;

    public Guid Id { get; private set; }
    public Guid DispositivoId { get; private set; }
    public Guid SectorId { get; private set; }
    public string DeviceCode { get; private set; } = string.Empty;
    public DateTime RecordedAtUtc { get; private set; }
    public DateTime Timestamp => RecordedAtUtc;
    public double HumidityPercentage { get; private set; }
    public decimal HumedadSuelo => (decimal)HumidityPercentage;
    public double TemperatureCelsius { get; private set; }
    public decimal HumedadAire { get; private set; }
    public int NivelBateriaPorcentaje { get; private set; }
    public double VoltajeBateria { get; private set; }

    private TelemetryRecord()
    {
    }

    /// <summary>Fábrica original, conservada para los productores HTTP existentes.</summary>
    public static TelemetryRecord Create(
        string deviceCode,
        double humidityPercentage,
        double temperatureCelsius,
        DateTime recordedAtUtc)
    {
        return CreateForSector(
            deviceCode,
            Guid.Empty,
            Guid.Empty,
            humidityPercentage,
            temperatureCelsius,
            0d,
            0,
            0d,
            recordedAtUtc);
    }

    /// <summary>Fábrica completa: valida los rangos físicos antes de persistir.</summary>
    public static TelemetryRecord CreateForSector(
        string deviceCode,
        Guid dispositivoId,
        Guid sectorId,
        double humedadSuelo,
        double temperaturaAire,
        double humedadAire,
        int nivelBateriaPorcentaje,
        double voltajeBateria,
        DateTime timestamp)
    {
        if (string.IsNullOrWhiteSpace(deviceCode))
        {
            throw new IotDomainException("El código del dispositivo (DeviceCode) es obligatorio.");
        }

        EnsureValidRanges(humedadSuelo, temperaturaAire, humedadAire, nivelBateriaPorcentaje);

        return new TelemetryRecord
        {
            Id = Guid.NewGuid(),
            DispositivoId = dispositivoId,
            SectorId = sectorId,
            DeviceCode = deviceCode.Trim(),
            HumidityPercentage = humedadSuelo,
            TemperatureCelsius = temperaturaAire,
            HumedadAire = (decimal)humedadAire,
            NivelBateriaPorcentaje = nivelBateriaPorcentaje,
            VoltajeBateria = voltajeBateria,
            RecordedAtUtc = timestamp
        };
    }

    /// <summary>
    /// Comprueba los rangos físicos coherentes. Las lecturas corruptas se
    /// descartan en el worker antes de llamar a la fábrica.
    /// </summary>
    public static bool EsValida(double humedadSuelo, double temperaturaAire, double humedadAire)
    {
        if (!double.IsFinite(humedadSuelo) || !double.IsFinite(temperaturaAire) || !double.IsFinite(humedadAire))
        {
            return false;
        }

        if (humedadSuelo == InvalidSensorReading ||
            temperaturaAire == InvalidSensorReading ||
            humedadAire == InvalidSensorReading)
        {
            return false;
        }

        return humedadSuelo >= MinHumidityPercentage && humedadSuelo <= MaxHumidityPercentage &&
               temperaturaAire >= MinTemperatureCelsius && temperaturaAire <= MaxTemperatureCelsius &&
               humedadAire >= MinHumidityPercentage && humedadAire <= MaxHumidityPercentage;
    }

    private static void EnsureValidRanges(
        double humedadSuelo,
        double temperaturaAire,
        double humedadAire,
        int nivelBateriaPorcentaje)
    {
        if (!double.IsFinite(humedadSuelo) || humedadSuelo == InvalidSensorReading ||
            humedadSuelo < MinHumidityPercentage || humedadSuelo > MaxHumidityPercentage)
        {
            throw new IotDomainException(
                $"La humedad del suelo ({humedadSuelo}%) debe estar entre {MinHumidityPercentage} y {MaxHumidityPercentage}.");
        }

        if (!double.IsFinite(humedadAire) || humedadAire == InvalidSensorReading ||
            humedadAire < MinHumidityPercentage || humedadAire > MaxHumidityPercentage)
        {
            throw new IotDomainException(
                $"La humedad ambiental ({humedadAire}%) debe estar entre {MinHumidityPercentage} y {MaxHumidityPercentage}.");
        }

        if (!double.IsFinite(temperaturaAire) || temperaturaAire == InvalidSensorReading ||
            temperaturaAire < MinTemperatureCelsius || temperaturaAire > MaxTemperatureCelsius)
        {
            throw new IotDomainException(
                $"La temperatura ({temperaturaAire}°C) debe estar entre {MinTemperatureCelsius} y {MaxTemperatureCelsius}.");
        }

        if (nivelBateriaPorcentaje is < 0 or > 100)
        {
            throw new IotDomainException(
                $"El nivel de batería ({nivelBateriaPorcentaje}%) debe estar entre 0 y 100.");
        }
    }
}
