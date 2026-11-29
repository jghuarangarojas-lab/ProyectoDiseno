using Irrigation.Domain.Enums;
using Irrigation.Domain.Exceptions;

namespace Irrigation.Domain.Entities;

/// <summary>
/// Orden de riego emitida por IoT o por un usuario, con trazabilidad de ACKs.
/// </summary>
public sealed class OrdenRiego
{
    public Guid Id { get; private set; }
    public Guid SectorId { get; private set; }
    public string CodigoSector { get; private set; } = string.Empty;
    public OrigenOrden Origen { get; private set; }
    public Guid? UsuarioId { get; private set; }
    public decimal? HumedadInicial { get; private set; }
    public int DuracionSolicitadaSegundos { get; private set; }
    public DateTime FechaSolicitud { get; private set; }
    public DateTime? FechaInicioReal { get; private set; }
    public DateTime? FechaFinReal { get; private set; }
    public EstadoOrdenRiego EstadoOrden { get; private set; }
    public bool AckAperturaRecibido { get; private set; }
    public bool AckCierreRecibido { get; private set; }
    public string? MotivoCancelacion { get; private set; }
    public bool SolicitudCierreEnviada { get; private set; }
    public DateTime? FechaSolicitudCierre { get; private set; }
    public DateTime? FechaUltimoIntentoCierre { get; private set; }
    public int IntentosCierre { get; private set; }

    private OrdenRiego()
    {
    }

    public static OrdenRiego Create(
        Guid sectorId,
        string codigoSector,
        OrigenOrden origen,
        Guid? usuarioId,
        decimal? humedadInicial,
        int duracionSolicitadaSegundos,
        DateTime utcNow)
    {
        if (sectorId == Guid.Empty)
        {
            throw new IrrigationDomainException("SectorId es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(codigoSector))
        {
            throw new IrrigationDomainException("CodigoSector es obligatorio.");
        }

        if (!Enum.IsDefined(origen))
        {
            throw new IrrigationDomainException("Origen de orden no válido.");
        }

        if (duracionSolicitadaSegundos < 1)
        {
            throw new IrrigationDomainException("La duración solicitada debe ser al menos un segundo.");
        }

        return new OrdenRiego
        {
            Id = Guid.NewGuid(),
            SectorId = sectorId,
            CodigoSector = codigoSector.Trim().ToUpperInvariant(),
            Origen = origen,
            UsuarioId = usuarioId,
            HumedadInicial = humedadInicial,
            DuracionSolicitadaSegundos = duracionSolicitadaSegundos,
            FechaSolicitud = utcNow,
            EstadoOrden = EstadoOrdenRiego.PendienteAck
        };
    }

    public void ConfirmarApertura(DateTime utcNow)
    {
        if (EstadoOrden != EstadoOrdenRiego.PendienteAck)
        {
            throw new IrrigationDomainException(
                $"No se puede confirmar la apertura de la orden {Id} en estado {EstadoOrden}.");
        }

        AckAperturaRecibido = true;
        FechaInicioReal = utcNow;
        EstadoOrden = EstadoOrdenRiego.EnEjecucion;
    }

    public void MarcarCierreSolicitado(DateTime utcNow)
    {
        if (EstadoOrden != EstadoOrdenRiego.EnEjecucion)
        {
            throw new IrrigationDomainException(
                $"No se puede solicitar cierre de la orden {Id} en estado {EstadoOrden}.");
        }

        SolicitudCierreEnviada = true;
        FechaSolicitudCierre = utcNow;
        FechaUltimoIntentoCierre = utcNow;
        IntentosCierre = 1;
    }

    /// <summary>
    /// Decide si corresponde reenviar CLOSE cuando no llegó el ACK. El intento se
    /// contabiliza antes de publicar para que un broker caído no provoque spam.
    /// Backoff exponencial acotado: base, 2×base, 4×base (máximo 8×base).
    /// </summary>
    public bool ReintentarCierre(DateTime utcNow, int timeoutAckSegundos, int maxIntentos = 3)
    {
        if (EstadoOrden != EstadoOrdenRiego.EnEjecucion ||
            !SolicitudCierreEnviada ||
            AckCierreRecibido ||
            FechaUltimoIntentoCierre is null ||
            IntentosCierre >= maxIntentos)
        {
            return false;
        }

        var baseSeconds = Math.Max(1, timeoutAckSegundos);
        var factor = 1 << Math.Min(Math.Max(0, IntentosCierre - 1), 3);
        var backoff = TimeSpan.FromSeconds(baseSeconds * factor);

        if (utcNow - FechaUltimoIntentoCierre.Value < backoff)
        {
            return false;
        }

        FechaUltimoIntentoCierre = utcNow;
        IntentosCierre++;
        return true;
    }

    /// <summary>
    /// Solicita cierre inmediato por emergencia o reconciliación sin descartar la
    /// orden: el estado se mantiene hasta que llegue el ACK o se agoten reintentos.
    /// </summary>
    public void SolicitarCierreEmergencia(DateTime utcNow, string motivo)
    {
        if (EstadoOrden is not (EstadoOrdenRiego.PendienteAck or EstadoOrdenRiego.EnEjecucion))
        {
            return;
        }

        SolicitudCierreEnviada = true;
        FechaSolicitudCierre ??= utcNow;
        FechaUltimoIntentoCierre = utcNow;
        IntentosCierre = Math.Max(1, IntentosCierre);
        MotivoCancelacion = Truncar(motivo, 256);
    }

    /// <summary>
    /// Deja la orden reintentable cuando falló la publicación del CLOSE. El
    /// watchdog reenviará en el siguiente ciclo sin duplicar el contador inicial.
    /// </summary>
    public void RegistrarFalloPublicacionCierre(DateTime utcNow, int timeoutAckSegundos)
    {
        if (!SolicitudCierreEnviada || AckCierreRecibido)
        {
            return;
        }

        FechaUltimoIntentoCierre = utcNow.AddSeconds(-(Math.Max(1, timeoutAckSegundos) + 1));
    }

    public bool AgotoReintentosCierre(int maxIntentos = 3) =>
        SolicitudCierreEnviada && !AckCierreRecibido && IntentosCierre >= maxIntentos;

    public void MarcarFalloCierre(DateTime utcNow, string motivo) =>
        MarcarTimeoutAck(utcNow, motivo);

    public void ConfirmarCierre(DateTime utcNow)
    {
        if (EstadoOrden != EstadoOrdenRiego.EnEjecucion)
        {
            throw new IrrigationDomainException(
                $"No se puede confirmar el cierre de la orden {Id} en estado {EstadoOrden}.");
        }

        AckCierreRecibido = true;
        FechaFinReal = utcNow;
        EstadoOrden = EstadoOrdenRiego.Completada;
    }

    public void MarcarTimeoutAck(DateTime utcNow, string motivo)
    {
        if (EstadoOrden is not (EstadoOrdenRiego.PendienteAck or EstadoOrdenRiego.EnEjecucion))
        {
            return;
        }

        EstadoOrden = EstadoOrdenRiego.TimeoutAck;
        FechaFinReal = utcNow;
        MotivoCancelacion = Truncar(motivo, 256);
    }

    public void CancelarPorEmergencia(DateTime utcNow, string motivo)
    {
        if (EstadoOrden is EstadoOrdenRiego.Completada or EstadoOrdenRiego.CanceladaEmergencia)
        {
            return;
        }

        EstadoOrden = EstadoOrdenRiego.CanceladaEmergencia;
        FechaFinReal = utcNow;
        MotivoCancelacion = Truncar(motivo, 256);
    }

    public void FallarPublicacion(DateTime utcNow, string motivo)
    {
        MarcarTimeoutAck(utcNow, $"No se pudo publicar el comando MQTT: {motivo}");
    }

    public int? ObtenerDuracionRealSegundos()
    {
        if (FechaInicioReal is null || FechaFinReal is null)
        {
            return null;
        }

        var duracion = (int)Math.Max(0, (FechaFinReal.Value - FechaInicioReal.Value).TotalSeconds);
        return duracion;
    }

    private static string Truncar(string value, int maxLength)
    {
        var texto = (value ?? string.Empty).Trim();
        return texto.Length <= maxLength ? texto : texto[..maxLength];
    }
}
