using MsCommercial.Application.Common;
using MsCommercial.Application.DTOs;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using MsCommercial.Domain.ValueObjects;
using Xunit;

namespace MsCommercial.Tests;

/// <summary>
/// SUNAT/OSE: el CDR ya recibido se conserva aunque un reintento vuelva a caer,
/// y el timeout es configurable despliegue por despliegue.
/// </summary>
public sealed class SunatResilienceTests
{
    [Fact]
    public void ReintentoQueCaeEnContingencia_ConservaElCdrPrevio()
    {
        var comprobante = CrearComprobante();
        const string cdr = "<cdr><ResponseCode>0</ResponseCode></cdr>";
        comprobante.RegistrarXml("<Invoice />", "digest", "QR");
        comprobante.MarcarAceptado(cdr);

        comprobante.MarcarContingencia("OSE sin respuesta");
        Assert.True(comprobante.PuedeReintentarse);
        comprobante.ReabrirParaReintento();
        comprobante.MarcarContingencia("OSE sin respuesta tras reintento");

        Assert.Equal(cdr, comprobante.CdrResponse);
        Assert.Equal("OSE sin respuesta tras reintento", comprobante.ContingenciaMotivo);
        Assert.Equal(EstadoSunat.EnContingencia, comprobante.EstadoSunat);
    }

    [Fact]
    public void ContingenciaSinCdrPrevio_GuardaElMotivoComoRespuesta()
    {
        var comprobante = CrearComprobante();
        comprobante.RegistrarXml("<Invoice />", "digest", "QR");

        comprobante.MarcarContingencia("Timeout de 9 segundos");

        Assert.Equal("Timeout de 9 segundos", comprobante.CdrResponse);
        Assert.Equal("Timeout de 9 segundos", comprobante.ContingenciaMotivo);
    }

    [Fact]
    public void SunatOptions_TimeoutPorDefecto_EsCuatroSegundos()
    {
        Assert.Equal(4, new SunatOptions().TimeoutSeconds);
    }

    private static Comprobante CrearComprobante()
    {
        var venta = Venta.Crear(
            codigoVenta: "VEN-SUNAT-TEST",
            cajaTurnoId: Guid.NewGuid(),
            cajeroId: Guid.NewGuid(),
            clienteId: null,
            clienteNombre: "Cliente prueba",
            clienteTipoDoc: ClienteTipoDoc.DNI,
            clienteNumeroDoc: "12345678",
            tipoVenta: TipoVenta.Minorista,
            medioPago: MedioPago.Efectivo,
            montoRecibido: 100m,
            requiereEnvio: false,
            items: new List<ItemVentaInput>
            {
                new(Guid.NewGuid(), "V001", "Violeta", TipoItem.PlantaLote, 1, 18m)
            },
            politicaMayorista: DescuentoMayorista.SinDescuento);

        return Comprobante.Crear(venta.Id, TipoComprobante.Boleta, "B001", 1, venta);
    }
}
