using Irrigation.Domain.Enums;
using Irrigation.Domain.Exceptions;

namespace Irrigation.Domain.Entities;

/// <summary>
/// Sector de riego (válvula) con su ciclo de vida y temporizadores de riego.
/// </summary>
public sealed class SectorRiego
{
    public Guid Id { get; private set; }
    public string CodigoSector { get; private set; } = string.Empty;
    public string NombreSector { get; private set; } = string.Empty;
    public int DuracionDefectoSegundos { get; private set; }
    public EstadoSectorRiego Estado { get; private set; } = EstadoSectorRiego.Reposo;
    public DateTime? FechaInicioRiegoActual { get; private set; }
    public DateTime? FechaFinProgramadaActual { get; private set; }
    public int DuracionSolicitadaActualSegundos { get; private set; }

    private SectorRiego()
    {
    }

    public static SectorRiego Create(string codigoSector, string nombreSector, int duracionDefectoSegundos)
    {
        if (string.IsNullOrWhiteSpace(codigoSector))
        {
            throw new IrrigationDomainException("CodigoSector es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(nombreSector))
        {
            throw new IrrigationDomainException("NombreSector es obligatorio.");
        }

        if (duracionDefectoSegundos < 1)
        {
            throw new IrrigationDomainException("La duración por defecto debe ser al menos un segundo.");
        }

        return new SectorRiego
        {
            Id = Guid.NewGuid(),
            CodigoSector = codigoSector.Trim().ToUpperInvariant(),
            NombreSector = nombreSector.Trim(),
            DuracionDefectoSegundos = duracionDefectoSegundos,
            Estado = EstadoSectorRiego.Reposo
        };
    }

    public bool EstaActivo => Estado is EstadoSectorRiego.Regando
        or EstadoSectorRiego.EsperandoAckApertura
        or EstadoSectorRiego.EsperandoAckCierre;

    public bool BloqueadoPorMantenimiento => Estado == EstadoSectorRiego.BloqueadoManual;

    public int ObtenerSegundosRestantes(DateTime utcNow)
    {
        if (FechaFinProgramadaActual is null)
        {
            return 0;
        }

        var restante = (FechaFinProgramadaActual.Value - utcNow).TotalSeconds;
        return restante <= 0 ? 0 : (int)Math.Ceiling(restante);
    }

    public void IniciarSolicitudRiego(int duracionSegundos, int maxDuracionContinuaSegundos)
    {
        if (Estado != EstadoSectorRiego.Reposo)
        {
            throw new IrrigationDomainException(
                $"El sector {CodigoSector} no está disponible (estado actual: {Estado}).");
        }

        if (duracionSegundos < 1)
        {
            throw new IrrigationDomainException("La duración de riego debe ser al menos un segundo.");
        }

        if (duracionSegundos > maxDuracionContinuaSegundos)
        {
            throw new IrrigationDomainException(
                $"La duración solicitada ({duracionSegundos}s) excede el máximo continuo de la bomba ({maxDuracionContinuaSegundos}s).");
        }

        Estado = EstadoSectorRiego.EsperandoAckApertura;
        DuracionSolicitadaActualSegundos = duracionSegundos;
        FechaInicioRiegoActual = null;
        FechaFinProgramadaActual = null;
    }

    public void ConfirmarAperturaHardware(DateTime utcNow)
    {
        if (Estado != EstadoSectorRiego.EsperandoAckApertura)
        {
            throw new IrrigationDomainException(
                $"No se puede confirmar la apertura del sector {CodigoSector} en estado {Estado}.");
        }

        Estado = EstadoSectorRiego.Regando;
        FechaInicioRiegoActual = utcNow;
        FechaFinProgramadaActual = utcNow.AddSeconds(DuracionSolicitadaActualSegundos);
    }

    public void MarcarEsperandoCierre()
    {
        if (Estado != EstadoSectorRiego.Regando)
        {
            throw new IrrigationDomainException(
                $"No se puede solicitar cierre del sector {CodigoSector} en estado {Estado}.");
        }

        Estado = EstadoSectorRiego.EsperandoAckCierre;
    }

    public void ConfirmarCierreHardware()
    {
        if (Estado is not (EstadoSectorRiego.EsperandoAckCierre or EstadoSectorRiego.Regando))
        {
            throw new IrrigationDomainException(
                $"No se puede confirmar el cierre del sector {CodigoSector} en estado {Estado}.");
        }

        LimpiarTemporizadores();
        Estado = EstadoSectorRiego.Reposo;
    }

    public void MarcarFalloHardware()
    {
        if (!EstaActivo)
        {
            throw new IrrigationDomainException(
                $"No se puede marcar fallo de hardware en el sector {CodigoSector} en estado {Estado}.");
        }

        LimpiarTemporizadores();
        Estado = EstadoSectorRiego.FalloHardware;
    }

    public void EstablecerBloqueoMantenimiento(bool bloquear)
    {
        if (bloquear)
        {
            if (Estado == EstadoSectorRiego.Reposo || Estado == EstadoSectorRiego.FalloHardware)
            {
                Estado = EstadoSectorRiego.BloqueadoManual;
                LimpiarTemporizadores();
            }

            return;
        }

        if (Estado == EstadoSectorRiego.BloqueadoManual)
        {
            Estado = EstadoSectorRiego.Reposo;
        }
    }

    public void CancelarPorEmergencia()
    {
        LimpiarTemporizadores();
        Estado = EstadoSectorRiego.Reposo;
    }

    private void LimpiarTemporizadores()
    {
        FechaInicioRiegoActual = null;
        FechaFinProgramadaActual = null;
        DuracionSolicitadaActualSegundos = 0;
    }
}
