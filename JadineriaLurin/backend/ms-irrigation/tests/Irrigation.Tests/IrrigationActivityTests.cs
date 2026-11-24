using System;
using Irrigation.Domain.Entities;
using Irrigation.Domain.Enums;
using Irrigation.Domain.Exceptions;
using Xunit;

namespace Irrigation.Tests;

public class IrrigationActivityTests
{
    private static readonly DateTime Now = new(2026, 11, 22, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SectorRiego_CicloDeRiego_ConfirmaAperturaYCierre()
    {
        var sector = SectorRiego.Create("SEC-01", "Sector norte", 300);

        sector.IniciarSolicitudRiego(300, 600);
        Assert.Equal(EstadoSectorRiego.EsperandoAckApertura, sector.Estado);

        sector.ConfirmarAperturaHardware(Now);
        Assert.Equal(EstadoSectorRiego.Regando, sector.Estado);
        Assert.Equal(Now.AddSeconds(300), sector.FechaFinProgramadaActual);
        Assert.Equal(300, sector.ObtenerSegundosRestantes(Now));

        sector.ConfirmarCierreHardware();
        Assert.Equal(EstadoSectorRiego.Reposo, sector.Estado);
        Assert.Null(sector.FechaInicioRiegoActual);
        Assert.Null(sector.FechaFinProgramadaActual);
    }

    [Fact]
    public void SectorRiego_BloqueadoManual_NoPuedeIniciarRiego()
    {
        var sector = SectorRiego.Create("SEC-02", "Sector sur", 180);
        sector.EstablecerBloqueoMantenimiento(true);

        Assert.Throws<IrrigationDomainException>(() => sector.IniciarSolicitudRiego(180, 600));
    }

    [Fact]
    public void ConfiguracionBomba_ParadaEmergencia_BloqueaApertura()
    {
        var configuracion = ConfiguracionBomba.CreateDefault();
        configuracion.ActivarParadaEmergencia();

        Assert.NotNull(configuracion.ObtenerMotivoBloqueo(60, 0, Now));
    }

    [Fact]
    public void ConfiguracionBomba_LimiteValvulasSimultaneas_BloqueaApertura()
    {
        var configuracion = ConfiguracionBomba.CreateDefault();

        Assert.Contains("válvulas simultáneas", configuracion.ObtenerMotivoBloqueo(60, 2, Now)!);
    }

    [Fact]
    public void ConfiguracionBomba_Enfriamiento_BloqueaHastaQueTranscurraElTiempo()
    {
        var configuracion = ConfiguracionBomba.CreateDefault();
        configuracion.RegistrarCierre(Now, 0);

        Assert.Equal(EstadoBomba.Enfriamiento, configuracion.EstadoBomba);
        Assert.Contains("enfriamiento", configuracion.ObtenerMotivoBloqueo(60, 0, Now)!);
        Assert.Null(configuracion.ObtenerMotivoBloqueo(60, 0, Now.AddMinutes(10)));
    }

    [Fact]
    public void OrdenRiego_Acks_TransicionaACompletada()
    {
        var sector = SectorRiego.Create("SEC-03", "Sector este", 120);
        var orden = OrdenRiego.Create(sector.Id, sector.CodigoSector, OrigenOrden.ManualUsuario, Guid.NewGuid(), null, 120, Now);

        Assert.Equal(EstadoOrdenRiego.PendienteAck, orden.EstadoOrden);

        orden.ConfirmarApertura(Now.AddSeconds(2));
        Assert.True(orden.AckAperturaRecibido);
        Assert.Equal(EstadoOrdenRiego.EnEjecucion, orden.EstadoOrden);

        orden.ConfirmarCierre(Now.AddSeconds(122));
        Assert.True(orden.AckCierreRecibido);
        Assert.Equal(EstadoOrdenRiego.Completada, orden.EstadoOrden);
        Assert.Equal(120, orden.ObtenerDuracionRealSegundos());
    }
}
