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

    public void MarcarCierreSolicitado()
    {
        if (EstadoOrden != EstadoOrdenRiego.EnEjecucion)
        {
            throw new IrrigationDomainException(
                $"No se puede solicitar cierre de la orden {Id} en estado {EstadoOrden}.");
        }

        SolicitudCierreEnviada = true;
    }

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
