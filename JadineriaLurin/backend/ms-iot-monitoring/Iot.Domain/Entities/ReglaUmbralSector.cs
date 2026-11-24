using Iot.Domain.Exceptions;

namespace Iot.Domain.Entities;

/// <summary>Resultado de evaluar una lectura contra la regla de 3 lecturas.</summary>
public sealed record ReglaEvaluacionResult(
    bool DebeDispararRiego,
    int LecturasConsecutivas);

/// <summary>
/// Agregado raíz de los umbrales por sector. Implementa la "Regla de 3 lecturas":
/// solo dispara riego automático después de tres lecturas consecutivas por debajo
/// del umbral mínimo de humedad del suelo.
/// </summary>
public class ReglaUmbralSector
{
    public const int LecturasRequeridas = 3;
    public const decimal HumedadMinima = 0m;
    public const decimal HumedadMaxima = 100m;
    public const decimal TemperaturaMinima = -10m;
    public const decimal TemperaturaMaxima = 65m;

    public Guid Id { get; private set; }
    public Guid SectorId { get; private set; }
    public string CodigoSector { get; private set; } = string.Empty;
    public decimal UmbralHumedadMinima { get; private set; }
    public decimal UmbralHumedadMaxima { get; private set; }
    public decimal TempAlertaMaxima { get; private set; }
    public int LecturasConsecutivasBajoUmbral { get; private set; }
    public bool RiegoAutomaticoHabilitado { get; private set; }
    public DateTime? UltimoDisparoRiego { get; private set; }
    public DateTime ActualizadoEnUtc { get; private set; }

    private ReglaUmbralSector()
    {
    }

    public static ReglaUmbralSector Create(
        Guid sectorId,
        string codigoSector,
        decimal umbralHumedadMinima,
        decimal umbralHumedadMaxima,
        decimal tempAlertaMaxima,
        bool riegoAutomaticoHabilitado,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(codigoSector))
        {
            throw new IotDomainException("El código de sector es obligatorio.");
        }

        Validate(umbralHumedadMinima, umbralHumedadMaxima, tempAlertaMaxima);

        return new ReglaUmbralSector
        {
            Id = Guid.NewGuid(),
            SectorId = sectorId == Guid.Empty ? Guid.NewGuid() : sectorId,
            CodigoSector = codigoSector.Trim(),
            UmbralHumedadMinima = umbralHumedadMinima,
            UmbralHumedadMaxima = umbralHumedadMaxima,
            TempAlertaMaxima = tempAlertaMaxima,
            RiegoAutomaticoHabilitado = riegoAutomaticoHabilitado,
            ActualizadoEnUtc = utcNow
        };
    }

    public void Update(
        decimal umbralHumedadMinima,
        decimal umbralHumedadMaxima,
        decimal tempAlertaMaxima,
        bool riegoAutomaticoHabilitado,
        DateTime utcNow)
    {
        Validate(umbralHumedadMinima, umbralHumedadMaxima, tempAlertaMaxima);

        UmbralHumedadMinima = umbralHumedadMinima;
        UmbralHumedadMaxima = umbralHumedadMaxima;
        TempAlertaMaxima = tempAlertaMaxima;
        RiegoAutomaticoHabilitado = riegoAutomaticoHabilitado;
        ActualizadoEnUtc = utcNow;
    }

    /// <summary>
    /// Evalúa cada lectura válida. Al alcanzar 3 lecturas consecutivas por debajo
    /// del mínimo con el riego automático habilitado, registra el disparo y
    /// reinicia el contador a cero.
    /// </summary>
    public ReglaEvaluacionResult EvaluarHumedad(decimal humedadSuelo)
    {
        if (humedadSuelo < UmbralHumedadMinima)
        {
            LecturasConsecutivasBajoUmbral++;

            if (LecturasConsecutivasBajoUmbral >= LecturasRequeridas &&
                RiegoAutomaticoHabilitado)
            {
                UltimoDisparoRiego = DateTime.UtcNow;
                LecturasConsecutivasBajoUmbral = 0;
                return new ReglaEvaluacionResult(true, 0);
            }

            return new ReglaEvaluacionResult(
                false,
                Math.Min(LecturasConsecutivasBajoUmbral, LecturasRequeridas));
        }

        LecturasConsecutivasBajoUmbral = 0;
        return new ReglaEvaluacionResult(false, 0);
    }

    private static void Validate(
        decimal umbralHumedadMinima,
        decimal umbralHumedadMaxima,
        decimal tempAlertaMaxima)
    {
        if (umbralHumedadMinima < HumedadMinima || umbralHumedadMinima > HumedadMaxima)
        {
            throw new IotDomainException(
                $"El umbral mínimo de humedad ({umbralHumedadMinima}%) debe estar entre 0 y 100.");
        }

        if (umbralHumedadMaxima < HumedadMinima || umbralHumedadMaxima > HumedadMaxima)
        {
            throw new IotDomainException(
                $"El umbral máximo de humedad ({umbralHumedadMaxima}%) debe estar entre 0 y 100.");
        }

        if (umbralHumedadMinima >= umbralHumedadMaxima)
        {
            throw new IotDomainException("La humedad mínima debe ser estrictamente menor que la máxima.");
        }

        if (tempAlertaMaxima < TemperaturaMinima || tempAlertaMaxima > TemperaturaMaxima)
        {
            throw new IotDomainException(
                $"La temperatura de alerta ({tempAlertaMaxima}°C) debe estar entre -10 y 65.");
        }
    }
}
