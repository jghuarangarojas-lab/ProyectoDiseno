using Irrigation.Domain.Enums;

namespace Irrigation.Domain.Entities;

/// <summary>
/// Configuración global y estado hidráulico de la bomba.
/// Aggregate root de las reglas de protección (concurrencia, enfriamiento y parada de emergencia).
/// </summary>
public sealed class ConfiguracionBomba
{
    public static readonly Guid DefaultId = Guid.Parse("6f1c7a52-9d0e-4d7f-a1bd-2f0b1e5c8a11");

    public const int DefaultMaxValvulasSimultaneas = 2;
    public const int DefaultTiempoEnfriamientoMinutos = 10;
    public const int DefaultMaxDuracionContinuaSegundos = 600;
    public const int DefaultTimeoutAckSegundos = 15;

    public Guid Id { get; private set; } = DefaultId;
    public string NombreBomba { get; private set; } = "Bomba principal";
    public int MaxValvulasSimultaneas { get; private set; } = DefaultMaxValvulasSimultaneas;
    public int TiempoEnfriamientoMinutos { get; private set; } = DefaultTiempoEnfriamientoMinutos;
    public int MaxDuracionContinuaSegundos { get; private set; } = DefaultMaxDuracionContinuaSegundos;
    public int TimeoutAckSegundos { get; private set; } = DefaultTimeoutAckSegundos;
    public EstadoBomba EstadoBomba { get; private set; } = EstadoBomba.Reposo;
    public DateTime? UltimoApagado { get; private set; }

    private ConfiguracionBomba()
    {
    }

    public static ConfiguracionBomba CreateDefault()
    {
        return new ConfiguracionBomba
        {
            Id = DefaultId,
            NombreBomba = "Bomba principal",
            MaxValvulasSimultaneas = DefaultMaxValvulasSimultaneas,
            TiempoEnfriamientoMinutos = DefaultTiempoEnfriamientoMinutos,
            MaxDuracionContinuaSegundos = DefaultMaxDuracionContinuaSegundos,
            TimeoutAckSegundos = DefaultTimeoutAckSegundos,
            EstadoBomba = EstadoBomba.Reposo
        };
    }

    public void Actualizar(
        int maxValvulasSimultaneas,
        int tiempoEnfriamientoMinutos,
        int maxDuracionContinuaSegundos,
        int? timeoutAckSegundos = null)
    {
        if (maxValvulasSimultaneas < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxValvulasSimultaneas), "Debe permitir al menos una válvula.");
        }

        if (tiempoEnfriamientoMinutos < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tiempoEnfriamientoMinutos), "No puede ser negativo.");
        }

        if (maxDuracionContinuaSegundos < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDuracionContinuaSegundos), "Debe ser al menos un segundo.");
        }

        MaxValvulasSimultaneas = maxValvulasSimultaneas;
        TiempoEnfriamientoMinutos = tiempoEnfriamientoMinutos;
        MaxDuracionContinuaSegundos = maxDuracionContinuaSegundos;

        if (timeoutAckSegundos.HasValue)
        {
            if (timeoutAckSegundos.Value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutAckSegundos), "Debe ser al menos un segundo.");
            }

            TimeoutAckSegundos = timeoutAckSegundos.Value;
        }
    }

    /// <summary>
    /// Recalcula el estado operativo según válvulas activas y enfriamiento.
    /// </summary>
    public void RefrescarEstado(DateTime utcNow, int valvulasActivas)
    {
        if (EstadoBomba == EstadoBomba.ParadaEmergencia)
        {
            return;
        }

        if (valvulasActivas > 0)
        {
            EstadoBomba = EstadoBomba.Operando;
            return;
        }

        EstadoBomba = EstaEnEnfriamiento(utcNow)
            ? EstadoBomba.Enfriamiento
            : EstadoBomba.Reposo;
    }

    /// <summary>
    /// Devuelve el motivo por el que no se puede abrir otra válvula, o null si es seguro.
    /// </summary>
    public string? ObtenerMotivoBloqueo(int duracionSegundos, int valvulasActivas, DateTime utcNow)
    {
        if (EstadoBomba == EstadoBomba.ParadaEmergencia)
        {
            return "La bomba está en parada de emergencia; no se pueden abrir válvulas.";
        }

        if (valvulasActivas >= MaxValvulasSimultaneas)
        {
            return $"Límite de válvulas simultáneas alcanzado ({valvulasActivas}/{MaxValvulasSimultaneas}).";
        }

        if (EstaEnEnfriamiento(utcNow))
        {
            var restante = CalcularSegundosEnfriamientoRestantes(utcNow);
            return $"La bomba está en enfriamiento; faltan {restante} segundos para poder arrancar.";
        }

        if (duracionSegundos > MaxDuracionContinuaSegundos)
        {
            return $"La duración solicitada ({duracionSegundos}s) excede el máximo continuo permitido ({MaxDuracionContinuaSegundos}s).";
        }

        return null;
    }

    public void RegistrarApertura()
    {
        EstadoBomba = EstadoBomba.Operando;
    }

    public void RegistrarCierre(DateTime utcNow, int valvulasActivas)
    {
        UltimoApagado = utcNow;
        RefrescarEstado(utcNow, valvulasActivas);
    }

    public void ActivarParadaEmergencia()
    {
        EstadoBomba = EstadoBomba.ParadaEmergencia;
    }

    public void ReiniciarParadaEmergencia(DateTime utcNow, int valvulasActivas)
    {
        if (EstadoBomba != EstadoBomba.ParadaEmergencia)
        {
            return;
        }

        // El reset manual de emergencia devuelve la bomba a reposo; el enfriamiento
        // se aplica únicamente tras un apagado normal de riego.
        UltimoApagado = null;
        EstadoBomba = valvulasActivas > 0 ? EstadoBomba.Operando : EstadoBomba.Reposo;
    }

    public int CalcularSegundosEnfriamientoRestantes(DateTime utcNow)
    {
        if (UltimoApagado is null)
        {
            return 0;
        }

        var fin = UltimoApagado.Value.AddMinutes(TiempoEnfriamientoMinutos);
        return fin <= utcNow ? 0 : (int)Math.Ceiling((fin - utcNow).TotalSeconds);
    }

    private bool EstaEnEnfriamiento(DateTime utcNow)
    {
        return CalcularSegundosEnfriamientoRestantes(utcNow) > 0;
    }
}
