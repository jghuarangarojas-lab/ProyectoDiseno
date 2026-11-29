using MsCommercial.Application.DTOs;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Application.Mapping;

internal static class CommercialMappings
{
    public static DetalleVentaDto MapDetalle(DetalleVenta detalle) => new(
        detalle.Id,
        detalle.ProductoId,
        detalle.Sku,
        detalle.ProductoNombre,
        detalle.TipoItem.ToCode(),
        detalle.Cantidad,
        detalle.PrecioUnitario,
        detalle.DescuentoItem,
        detalle.SubtotalItem);

    public static ComprobanteDto MapComprobante(Comprobante comprobante) => new(
        comprobante.Id,
        comprobante.VentaId,
        comprobante.Serie,
        comprobante.NumeroCorrelativo,
        comprobante.NumeroCompleto,
        comprobante.Tipo.ToCode(),
        comprobante.EstadoSunat.ToCode(),
        comprobante.XmlDigestValue,
        comprobante.CdrResponse,
        comprobante.QrData,
        comprobante.PdfUrl,
        comprobante.FechaEmision);

    public static VentaDetailDto MapVenta(
        Venta venta,
        Comprobante? comprobante,
        Guid? deliveryOrderId = null,
        string? deliveryError = null,
        string estadoVenta = "Confirmada",
        int deliveryRetryAttempts = 0,
        string? concurrencyToken = null) => new(
        venta.Id,
        venta.CodigoVenta,
        venta.CajaTurnoId,
        venta.FechaVenta,
        venta.ClienteId,
        venta.ClienteNombre,
        venta.ClienteTipoDoc.ToCode(),
        venta.ClienteNumeroDoc,
        venta.CajeroId,
        venta.TipoVenta.ToCode(),
        venta.Subtotal,
        venta.DescuentoTotal,
        venta.Igv,
        venta.Total,
        venta.MedioPago.ToCode(),
        venta.MontoRecibido,
        venta.Vuelto,
        venta.RequiereEnvio,
        venta.Detalles.Select(MapDetalle).ToList(),
        comprobante is null ? null : MapComprobante(comprobante),
        deliveryOrderId,
        deliveryError,
        estadoVenta,
        deliveryRetryAttempts,
        concurrencyToken);

    public static VentaSummaryDto MapSummary(Venta venta) => new(
        venta.Id,
        venta.CodigoVenta,
        venta.FechaVenta,
        venta.ClienteNombre,
        venta.ClienteTipoDoc.ToCode(),
        venta.ClienteNumeroDoc,
        venta.TipoVenta.ToCode(),
        venta.MedioPago.ToCode(),
        venta.Subtotal,
        venta.DescuentoTotal,
        venta.Igv,
        venta.Total,
        venta.RequiereEnvio,
        venta.Comprobante?.Tipo.ToCode(),
        venta.Comprobante?.Serie,
        venta.Comprobante?.NumeroCorrelativo,
        venta.Comprobante?.NumeroCompleto,
        venta.Comprobante?.EstadoSunat.ToCode());
}
