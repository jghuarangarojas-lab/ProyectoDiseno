using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;
using Xunit;

namespace MsServices.Tests;

public class CitaMantenimientoTests
{
    private static readonly DateTime Inicio = new(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2026, 6, 1, 11, 0, 0, DateTimeKind.Utc);

    private static CitaMantenimiento CrearCita(
        Guid? jardineroId = null,
        DateTime? inicio = null,
        DateTime? fin = null) =>
        CitaMantenimiento.Crear(
            Guid.NewGuid(),
            null,
            jardineroId ?? Guid.NewGuid(),
            TipoServicioMantenimiento.Poda,
            inicio ?? Inicio,
            fin ?? Fin,
            "Av. Los Jardines 123, Lurín",
            EstadoPagoCita.Pendiente,
            DateTime.UtcNow);

    [Fact]
    public void Crear_IniciaProgramadaYPendiente()
    {
        var cita = CrearCita();

        Assert.Equal(EstadoCita.Programada, cita.EstadoCita);
        Assert.Equal(EstadoPagoCita.Pendiente, cita.EstadoPago);
        Assert.True(cita.EstaActiva);
    }

    [Fact]
    public void Crear_ConFechasInvalidas_EsRechazado()
    {
        Assert.Throws<DomainException>(() => CrearCita(fin: Inicio));
        Assert.Throws<DomainException>(() => CrearCita(inicio: Fin, fin: Inicio));
    }

    [Fact]
    public void Crear_SinClienteJardineroODireccion_EsRechazado()
    {
        var ahora = DateTime.UtcNow;

        Assert.Throws<DomainException>(() => CitaMantenimiento.Crear(
            Guid.Empty, null, Guid.NewGuid(), TipoServicioMantenimiento.Poda,
            Inicio, Fin, "Dirección", EstadoPagoCita.Pendiente, ahora));

        Assert.Throws<DomainException>(() => CitaMantenimiento.Crear(
            Guid.NewGuid(), null, Guid.Empty, TipoServicioMantenimiento.Poda,
            Inicio, Fin, "Dirección", EstadoPagoCita.Pendiente, ahora));

        Assert.Throws<DomainException>(() => CitaMantenimiento.Crear(
            Guid.NewGuid(), null, Guid.NewGuid(), TipoServicioMantenimiento.Poda,
            Inicio, Fin, " ", EstadoPagoCita.Pendiente, ahora));
    }

    [Fact]
    public void SeCruzaCon_DetectaSolapamientos()
    {
        var cita = CrearCita();

        Assert.True(cita.SeCruzaCon(Inicio.AddMinutes(-30), Inicio.AddMinutes(30)));
        Assert.True(cita.SeCruzaCon(Inicio.AddHours(1), Fin.AddHours(1)));
        Assert.True(cita.SeCruzaCon(Inicio, Fin));

        Assert.False(cita.SeCruzaCon(Fin, Fin.AddHours(1)));
        Assert.False(cita.SeCruzaCon(Inicio.AddHours(-2), Inicio));
    }

    [Fact]
    public void SeCruzaCon_CitaCancelada_NoBloquea()
    {
        var cita = CrearCita();
        cita.ActualizarEstado(EstadoCita.Cancelada, null, null, DateTime.UtcNow);

        Assert.False(cita.EstaActiva);
        Assert.False(cita.SeCruzaCon(Inicio, Fin));
    }

    [Fact]
    public void ActualizarEstado_RespetaTransiciones()
    {
        var cita = CrearCita();

        cita.ActualizarEstado(EstadoCita.EnProceso, EstadoPagoCita.Pagado, "En camino", DateTime.UtcNow);
        Assert.Equal(EstadoCita.EnProceso, cita.EstadoCita);
        Assert.Equal(EstadoPagoCita.Pagado, cita.EstadoPago);
        Assert.Equal("En camino", cita.NotasCampo);

        cita.ActualizarEstado(EstadoCita.Completada, null, null, DateTime.UtcNow);
        Assert.Equal(EstadoCita.Completada, cita.EstadoCita);

        Assert.Throws<DomainException>(() =>
            cita.ActualizarEstado(EstadoCita.Programada, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Reprogramar_ValidaEstadoYFechas()
    {
        var cita = CrearCita();
        var nuevoInicio = Inicio.AddDays(1);
        var nuevoFin = Fin.AddDays(1);

        cita.Reprogramar(nuevoInicio, nuevoFin, DateTime.UtcNow);
        Assert.Equal(nuevoInicio, cita.FechaInicio);

        Assert.Throws<DomainException>(() => cita.Reprogramar(nuevoFin, nuevoInicio, DateTime.UtcNow));

        cita.ActualizarEstado(EstadoCita.Cancelada, null, null, DateTime.UtcNow);
        Assert.Throws<DomainException>(() =>
            cita.Reprogramar(nuevoInicio.AddDays(2), nuevoFin.AddDays(2), DateTime.UtcNow));
    }
}
