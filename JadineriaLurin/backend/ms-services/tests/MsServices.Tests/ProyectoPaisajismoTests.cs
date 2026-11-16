using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;
using Xunit;

namespace MsServices.Tests;

public class ProyectoPaisajismoTests
{
    private static ProyectoPaisajismo CrearProyecto() => ProyectoPaisajismo.Crear(
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Jardín frontal",
        "Diseño e instalación de jardín con riego tecnificado",
        "Mz. C Lote 12, Lurín",
        DateTime.UtcNow);

    private static void EnviarPropuesta(ProyectoPaisajismo proyecto, decimal monto = 4500m)
    {
        proyecto.RegistrarPropuesta(
            monto,
            "Propuesta técnica con especies nativas y riego por goteo.",
            nameof(EstadoProyectoEnum.PresupuestoEnviado),
            DateTime.UtcNow);
    }

    private static CuotaPago Cuota(ProyectoPaisajismo proyecto, int numero, decimal monto) =>
        CuotaPago.Crear(proyecto.Id, numero, $"Cuota {numero}", monto, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30 * numero)));

    [Fact]
    public void Crear_IniciaEnSolicitudConPresupuestoCero()
    {
        var proyecto = CrearProyecto();

        Assert.Equal(EstadoProyectoEnum.Solicitud, proyecto.Estado);
        Assert.Equal(0m, proyecto.PresupuestoTotal);
        Assert.StartsWith("PRY-", proyecto.CodigoProyecto);
        Assert.Empty(proyecto.Cuotas);
        Assert.Null(proyecto.Contrato);
    }

    [Fact]
    public void Crear_SinDatosObligatorios_EsRechazado()
    {
        var fecha = DateTime.UtcNow;

        Assert.Throws<DomainException>(() => ProyectoPaisajismo.Crear(
            Guid.Empty, Guid.NewGuid(), "X", "X", "X", fecha));
        Assert.Throws<DomainException>(() => ProyectoPaisajismo.Crear(
            Guid.NewGuid(), Guid.Empty, "X", "X", "X", fecha));
        Assert.Throws<DomainException>(() => ProyectoPaisajismo.Crear(
            Guid.NewGuid(), Guid.NewGuid(), " ", "X", "X", fecha));
        Assert.Throws<DomainException>(() => ProyectoPaisajismo.Crear(
            Guid.NewGuid(), Guid.NewGuid(), "X", " ", "X", fecha));
        Assert.Throws<DomainException>(() => ProyectoPaisajismo.Crear(
            Guid.NewGuid(), Guid.NewGuid(), "X", "X", " ", fecha));
    }

    [Fact]
    public void RegistrarPropuesta_AvancePermitidoLlegaAPresupuestoEnviado()
    {
        var proyecto = CrearProyecto();

        EnviarPropuesta(proyecto);

        Assert.Equal(EstadoProyectoEnum.PresupuestoEnviado, proyecto.Estado);
        Assert.Equal(4500m, proyecto.PresupuestoTotal);
        Assert.NotNull(proyecto.DescripcionTecnica);
    }

    [Fact]
    public void RegistrarPropuesta_PresupuestoNoPositivo_EsRechazado()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(() => proyecto.RegistrarPropuesta(
            0m, "Detalle", null, DateTime.UtcNow));
    }

    [Fact]
    public void RegistrarPropuesta_ConAvanceDistinto_EsRechazado()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(() => proyecto.RegistrarPropuesta(
            1000m, "Detalle", nameof(EstadoProyectoEnum.DisenoAprobado), DateTime.UtcNow));
    }

    [Fact]
    public void AprobarDiseno_SinPresupuesto_EsRechazado()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(() => proyecto.AprobarDiseno(null, DateTime.UtcNow));
    }

    [Fact]
    public void AprobarDiseno_FueraDePresupuestoEnviado_EsRechazado()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(() => proyecto.AprobarDiseno(null, DateTime.UtcNow));
        Assert.Equal(EstadoProyectoEnum.Solicitud, proyecto.Estado);
    }

    [Fact]
    public void AprobarDiseno_DesdePresupuestoEnviado_LoPasaADisenoAprobado()
    {
        var proyecto = CrearProyecto();
        EnviarPropuesta(proyecto);

        proyecto.AprobarDiseno("  Me gusta el diseño  ", DateTime.UtcNow);

        Assert.Equal(EstadoProyectoEnum.DisenoAprobado, proyecto.Estado);
        Assert.Equal("Me gusta el diseño", proyecto.ComentariosCliente);
    }

    [Fact]
    public void AsegurarFirmaPermitida_SoloDesdeDisenoAprobado()
    {
        var proyecto = CrearProyecto();
        EnviarPropuesta(proyecto);

        Assert.Throws<DomainException>(() => proyecto.AsegurarFirmaPermitida());

        proyecto.AprobarDiseno(null, DateTime.UtcNow);
        proyecto.EstablecerCuotas(new[] { Cuota(proyecto, 1, 4500m) }, DateTime.UtcNow);

        proyecto.AsegurarFirmaPermitida();
    }

    [Fact]
    public void EstablecerCuotas_SumaDistintaAlPresupuesto_EsRechazada()
    {
        var proyecto = CrearProyecto();
        EnviarPropuesta(proyecto, 3000m);

        var cuotas = new[]
        {
            Cuota(proyecto, 1, 1000m),
            Cuota(proyecto, 2, 1000m)
        };

        var ex = Assert.Throws<DomainException>(
            () => proyecto.EstablecerCuotas(cuotas, DateTime.UtcNow));

        Assert.Contains("presupuesto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EstablecerCuotas_SumaExacta_LasRegistraOrdenadas()
    {
        var proyecto = CrearProyecto();
        EnviarPropuesta(proyecto, 3000m);

        proyecto.EstablecerCuotas(new[]
        {
            Cuota(proyecto, 3, 1000m),
            Cuota(proyecto, 1, 1000m),
            Cuota(proyecto, 2, 1000m)
        }, DateTime.UtcNow);

        Assert.Equal(new[] { 1, 2, 3 }, proyecto.Cuotas.Select(c => c.NumeroCuota));
        Assert.Equal(3000m, proyecto.Cuotas.Sum(c => c.Monto));
    }

    [Fact]
    public void EstablecerCuotas_NumerosRepetidos_EsRechazado()
    {
        var proyecto = CrearProyecto();
        EnviarPropuesta(proyecto, 2000m);

        Assert.Throws<DomainException>(() => proyecto.EstablecerCuotas(new[]
        {
            Cuota(proyecto, 1, 1000m),
            Cuota(proyecto, 1, 1000m)
        }, DateTime.UtcNow));
    }

    [Fact]
    public void EstablecerCuotas_SinPresupuesto_EsRechazado()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(
            () => proyecto.EstablecerCuotas(new[] { Cuota(proyecto, 1, 1000m) }, DateTime.UtcNow));
    }

    [Fact]
    public void MarcarContratado_SinCuotas_EsRechazado()
    {
        var proyecto = CrearProyecto();
        EnviarPropuesta(proyecto);
        proyecto.AprobarDiseno(null, DateTime.UtcNow);

        Assert.Throws<DomainException>(() => proyecto.MarcarContratado(DateTime.UtcNow));
        Assert.Equal(EstadoProyectoEnum.DisenoAprobado, proyecto.Estado);
    }

    [Fact]
    public void CambiarEstado_RespetaTransicionesYEstadosFinales()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(() => proyecto.CambiarEstado(
            EstadoProyectoEnum.DisenoAprobado, DateTime.UtcNow));

        proyecto.CambiarEstado(EstadoProyectoEnum.Cancelado, DateTime.UtcNow);
        Assert.Equal(EstadoProyectoEnum.Cancelado, proyecto.Estado);

        Assert.Throws<DomainException>(() => proyecto.CambiarEstado(
            EstadoProyectoEnum.VisitaTecnica, DateTime.UtcNow));
    }

    [Fact]
    public void CambiarEstado_AlMismoEstado_EsRechazado()
    {
        var proyecto = CrearProyecto();

        Assert.Throws<DomainException>(() => proyecto.CambiarEstado(
            EstadoProyectoEnum.Solicitud, DateTime.UtcNow));
    }

    [Fact]
    public void AgregarArchivo_DeOtroProyecto_EsRechazado()
    {
        var proyecto = CrearProyecto();
        var archivo = ArchivoTecnico.Crear(
            Guid.NewGuid(), "plano.pdf", TipoArchivo.Plano2D, "/files/plano.pdf", "v1", DateTime.UtcNow);

        Assert.Throws<DomainException>(() => proyecto.AgregarArchivo(archivo, DateTime.UtcNow));
    }
}
