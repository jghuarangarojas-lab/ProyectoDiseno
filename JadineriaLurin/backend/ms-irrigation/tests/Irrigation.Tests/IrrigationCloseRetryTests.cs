using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Irrigation.Application.DTOs.Responses;
using Irrigation.Application.Interfaces.Messaging;
using Irrigation.Application.Interfaces.Repositories;
using Irrigation.Application.Interfaces.Realtime;
using Irrigation.Application.Interfaces.Services;
using Irrigation.Application.Messaging;
using Irrigation.Application.Services;
using Irrigation.Domain.Entities;
using Irrigation.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Irrigation.Tests;

public class IrrigationCloseRetryTests
{
    private static readonly DateTime T0 = new(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void OrdenRiego_Cierre_ReintentosRespetaBackoffYLimite()
    {
        var (orden, _) = CrearOrdenEnEjecucion();

        orden.MarcarCierreSolicitado(T0.AddSeconds(120));
        Assert.Equal(1, orden.IntentosCierre);
        Assert.Equal(T0.AddSeconds(120), orden.FechaSolicitudCierre);

        Assert.False(orden.ReintentarCierre(T0.AddSeconds(125), 15));
        Assert.Equal(1, orden.IntentosCierre);

        Assert.True(orden.ReintentarCierre(T0.AddSeconds(135), 15));
        Assert.Equal(2, orden.IntentosCierre);

        // Backoff exponencial: 15s, 30s, 60s.
        Assert.False(orden.ReintentarCierre(T0.AddSeconds(150), 15));
        Assert.True(orden.ReintentarCierre(T0.AddSeconds(165), 15));
        Assert.Equal(3, orden.IntentosCierre);

        Assert.False(orden.ReintentarCierre(T0.AddSeconds(200), 15));
        Assert.True(orden.AgotoReintentosCierre());

        orden.MarcarFalloCierre(T0.AddSeconds(165), "Sin ACK CLOSED tras 3 reintentos.");
        Assert.Equal(EstadoOrdenRiego.TimeoutAck, orden.EstadoOrden);
        Assert.Equal(T0.AddSeconds(165), orden.FechaFinReal);
        Assert.Contains("Sin ACK CLOSED", orden.MotivoCancelacion);
    }

    [Fact]
    public void OrdenRiego_ReintentarCierre_NoAplicaDespuesDelAck()
    {
        var (orden, _) = CrearOrdenEnEjecucion();

        orden.MarcarCierreSolicitado(T0.AddSeconds(120));
        orden.ConfirmarCierre(T0.AddSeconds(121));

        Assert.False(orden.ReintentarCierre(T0.AddSeconds(200), 15));
        Assert.Equal(1, orden.IntentosCierre);
    }

    [Fact]
    public async Task Watchdog_TimeoutAckApertura_RegistraApagadoYEnfriamiento()
    {
        var sector = SectorRiego.Create("SEC-TO", "Timeout ACK", 300);
        sector.IniciarSolicitudRiego(300, 600);
        var orden = OrdenRiego.Create(sector.Id, sector.CodigoSector, OrigenOrden.ManualUsuario, null, null, 300, T0);

        var harness = new Harness(T0.AddSeconds(16));
        harness.Ordenes
            .Setup(r => r.ListPendingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrdenRiego> { orden });
        harness.Sectores
            .Setup(r => r.GetByIdAsync(sector.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sector);

        await harness.Service.RunScheduledChecksAsync();

        Assert.Equal(EstadoOrdenRiego.TimeoutAck, orden.EstadoOrden);
        Assert.Equal(EstadoSectorRiego.FalloHardware, sector.Estado);
        Assert.Equal(T0.AddSeconds(16), harness.Config.UltimoApagado);
        Assert.Equal(EstadoBomba.Enfriamiento, harness.Config.EstadoBomba);
        harness.Publisher.Verify(
            p => p.PublishCloseAsync(It.IsAny<ValveCommandMessage>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Watchdog_CierreSinAck_ReintentaConBackoffYAgotaSinSpam()
    {
        var sector = SectorRiego.Create("SEC-RT", "Reintento CLOSE", 300);
        sector.IniciarSolicitudRiego(300, 600);
        sector.ConfirmarAperturaHardware(T0);
        sector.MarcarEsperandoCierre();

        var orden = OrdenRiego.Create(sector.Id, sector.CodigoSector, OrigenOrden.ManualUsuario, null, null, 300, T0);
        orden.ConfirmarApertura(T0);
        orden.MarcarCierreSolicitado(T0);

        var harness = new Harness(T0.AddSeconds(5));
        harness.Ordenes
            .Setup(r => r.ListExecutingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrdenRiego> { orden });
        harness.Sectores
            .Setup(r => r.GetByIdAsync(sector.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sector);

        await harness.Service.RunScheduledChecksAsync();
        Assert.Equal(0, harness.CierreCount);
        Assert.Equal(1, orden.IntentosCierre);

        harness.Ahora = T0.AddSeconds(20);
        await harness.Service.RunScheduledChecksAsync();
        Assert.Equal(1, harness.CierreCount);
        Assert.Equal(2, orden.IntentosCierre);

        harness.Ahora = T0.AddSeconds(35);
        await harness.Service.RunScheduledChecksAsync();
        Assert.Equal(1, harness.CierreCount);
        Assert.Equal(2, orden.IntentosCierre);

        // Segundo backoff = 30s: tercer intento en T0+50.
        harness.Ahora = T0.AddSeconds(50);
        await harness.Service.RunScheduledChecksAsync();
        Assert.Equal(2, harness.CierreCount);
        Assert.Equal(3, orden.IntentosCierre);

        // Agotados los 3 intentos: fallo duro, sin más publicaciones.
        harness.Ahora = T0.AddSeconds(120);
        await harness.Service.RunScheduledChecksAsync();
        Assert.Equal(2, harness.CierreCount);
        Assert.Equal(EstadoOrdenRiego.TimeoutAck, orden.EstadoOrden);
        Assert.Equal(EstadoSectorRiego.FalloHardware, sector.Estado);
        Assert.Equal(EstadoBomba.Enfriamiento, harness.Config.EstadoBomba);
        harness.Notifier.Verify(n =>
            n.NotifyPumpProtectionAlertAsync(
                It.Is<PumpAlertDto>(a => a.TipoAlerta == "TIMEOUT_ACK_CIERRE"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Watchdog_FalloPublicacionCierre_DejaLaOrdenReintentable()
    {
        var (orden, sector) = CrearOrdenEnEjecucion();
        sector.MarcarEsperandoCierre();
        orden.MarcarCierreSolicitado(T0);

        var harness = new Harness(T0.AddSeconds(20));
        harness.Ordenes
            .Setup(r => r.ListExecutingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrdenRiego> { orden });
        harness.Sectores
            .Setup(r => r.GetByIdAsync(sector.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sector);
        harness.Publisher
            .Setup(p => p.PublishCloseAsync(It.IsAny<ValveCommandMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("broker caído"));

        await harness.Service.RunScheduledChecksAsync();

        Assert.Equal(2, orden.IntentosCierre);
        Assert.True(orden.FechaUltimoIntentoCierre <= T0.AddSeconds(5));
        Assert.Equal(EstadoOrdenRiego.EnEjecucion, orden.EstadoOrden);
        harness.Notifier.Verify(n =>
            n.NotifyPumpProtectionAlertAsync(
                It.Is<PumpAlertDto>(a => a.TipoAlerta == "FALLO_PUBLICACION_MQTT_CIERRE"),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // El siguiente ciclo debe reenviar aunque el broker siga caído al publicar.
        harness.Publisher
            .Setup(p => p.PublishCloseAsync(It.IsAny<ValveCommandMessage>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                harness.RegistrarCierrePublicado();
                return Task.CompletedTask;
            });
        harness.Ahora = T0.AddSeconds(35);
        await harness.Service.RunScheduledChecksAsync();

        Assert.Equal(1, harness.CierreCount);
        Assert.Equal(3, orden.IntentosCierre);
    }

    [Fact]
    public async Task HandleValveAck_SinOrdenRiegoId_NoCierraOtraOrden()
    {
        var sector = SectorRiego.Create("SEC-ACK", "ACK sin correlación", 300);
        sector.IniciarSolicitudRiego(300, 600);
        var orden = OrdenRiego.Create(sector.Id, sector.CodigoSector, OrigenOrden.ManualUsuario, null, null, 300, T0);

        var harness = new Harness(T0.AddSeconds(1));

        await harness.Service.HandleValveAckAsync(new ValveAckMessage(
            null, sector.CodigoSector, "OPENED", true, T0.AddSeconds(1)));

        Assert.Equal(EstadoOrdenRiego.PendienteAck, orden.EstadoOrden);
        Assert.Equal(0, harness.CierreCount);
    }

    [Fact]
    public async Task EmergencyStop_MantieneOrdenHastaAckDeCierre()
    {
        var (orden, sector) = CrearOrdenEnEjecucion();
        var harness = new Harness(T0.AddSeconds(1));
        harness.Ordenes
            .Setup(r => r.ListExecutingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrdenRiego> { orden });
        harness.Sectores
            .Setup(r => r.GetByIdAsync(sector.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sector);

        await harness.Service.EmergencyStopAsync();

        Assert.Equal(EstadoOrdenRiego.EnEjecucion, orden.EstadoOrden);
        Assert.True(orden.SolicitudCierreEnviada);
        Assert.Equal(1, harness.CierreCount);
    }

    [Fact]
    public async Task ReconcileOnStartup_OrdenHuérfana_PublicaCierre()
    {
        var (orden, sector) = CrearOrdenEnEjecucion();
        var harness = new Harness(T0.AddSeconds(1));
        harness.Ordenes
            .Setup(r => r.ListExecutingAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrdenRiego> { orden });
        harness.Sectores
            .Setup(r => r.GetByIdAsync(sector.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sector);

        await harness.Service.ReconcileOnStartupAsync();

        Assert.True(orden.SolicitudCierreEnviada);
        Assert.Equal(EstadoOrdenRiego.EnEjecucion, orden.EstadoOrden);
        Assert.Equal(1, harness.CierreCount);
        harness.Notifier.Verify(n =>
            n.NotifyPumpProtectionAlertAsync(
                It.Is<PumpAlertDto>(a => a.TipoAlerta == "RECONCILIACION_ARRANQUE"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static (OrdenRiego Orden, SectorRiego Sector) CrearOrdenEnEjecucion()
    {
        var sector = SectorRiego.Create("SEC-DOM", "Dominio", 300);
        sector.IniciarSolicitudRiego(300, 600);
        sector.ConfirmarAperturaHardware(T0);

        var orden = OrdenRiego.Create(sector.Id, sector.CodigoSector, OrigenOrden.ManualUsuario, null, null, 300, T0);
        orden.ConfirmarApertura(T0);
        return (orden, sector);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public FixedTimeProvider(DateTime utcNow) => UtcNow = utcNow;

        public DateTime UtcNow { get; set; }

        public override DateTimeOffset GetUtcNow() => new(UtcNow);
    }

    private sealed class Harness
    {
        public Harness(DateTime ahora)
        {
            Time = new FixedTimeProvider(ahora);
            Config = ConfiguracionBomba.CreateDefault();

            Pump = new Mock<IPumpConfigRepository>();
            Pump.Setup(r => r.GetOrCreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Config);
            Pump.Setup(r => r.GetLockedOrCreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Config);

            Sectores = new Mock<ISectorRiegoRepository>();
            Sectores.Setup(r => r.CountActiveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            Ordenes = new Mock<IOrdenRiegoRepository>();
            Ordenes.Setup(r => r.ListPendingAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<OrdenRiego>());
            Ordenes.Setup(r => r.ListExecutingAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<OrdenRiego>());

            Publisher = new Mock<IValveCommandPublisher>();
            Publisher.Setup(p => p.PublishOpenAsync(It.IsAny<ValveCommandMessage>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Publisher.Setup(p => p.PublishCloseAsync(It.IsAny<ValveCommandMessage>(), It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    CierreCount++;
                    return Task.CompletedTask;
                });

            Notifier = new Mock<IIrrigationRealtimeNotifier>();
            Notifier.Setup(n => n.NotifyCountdownAsync(It.IsAny<SectorCountdownDto>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Notifier.Setup(n => n.NotifyHardwareAckAsync(It.IsAny<HardwareAckEventDto>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Notifier.Setup(n => n.NotifyPumpProtectionAlertAsync(It.IsAny<PumpAlertDto>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var gate = new Mock<IIrrigationOperationGate>();
            gate.Setup(g => g.AcquireAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Mock.Of<IDisposable>());

            var transaction = new Mock<IIrrigationTransaction>();
            transaction
                .Setup(t => t.CommitAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var uow = new Mock<IIrrigationUnitOfWork>();
            uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            uow.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(transaction.Object);

            Service = new IrrigationControlService(
                Pump.Object,
                Sectores.Object,
                Ordenes.Object,
                uow.Object,
                Publisher.Object,
                Notifier.Object,
                gate.Object,
                Time,
                NullLogger<IrrigationControlService>.Instance);
        }

        public FixedTimeProvider Time { get; }
        public DateTime Ahora { get => Time.UtcNow; set => Time.UtcNow = value; }
        public ConfiguracionBomba Config { get; }
        public Mock<IPumpConfigRepository> Pump { get; }
        public Mock<ISectorRiegoRepository> Sectores { get; }
        public Mock<IOrdenRiegoRepository> Ordenes { get; }
        public Mock<IValveCommandPublisher> Publisher { get; }
        public Mock<IIrrigationRealtimeNotifier> Notifier { get; }
        public IrrigationControlService Service { get; }
        public int CierreCount { get; private set; }

        public void RegistrarCierrePublicado() => CierreCount++;
    }
}
