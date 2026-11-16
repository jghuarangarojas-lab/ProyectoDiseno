using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MsCommercial.Infrastructure.Documents;

/// <summary>Ticketera térmica de 80 mm con código QR SUNAT, totales y resumen SHA-256.</summary>
public sealed class QuestPdfReceiptGenerator : IReceiptPdfGenerator
{
    private readonly CommercialIssuerOptions _issuer;

    static QuestPdfReceiptGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public QuestPdfReceiptGenerator(IOptions<CommercialIssuerOptions> issuer)
    {
        _issuer = issuer.Value;
    }

    public byte[] Generate(Venta venta, Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(comprobante);

        var qrImage = BuildQrImage(comprobante.QrData);
        var tipo = comprobante.Tipo == TipoComprobante.Factura ? "FACTURA ELECTRÓNICA" : "BOLETA DE VENTA ELECTRÓNICA";

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.ContinuousSize(80, Unit.Millimetre);
                page.Margin(4, Unit.Millimetre);
                page.DefaultTextStyle(text => text.FontSize(7).FontColor(Colors.Black));

                page.Header().Column(header =>
                {
                    header.Item().AlignCenter().Text(_issuer.NombreComercial).Bold().FontSize(10);
                    header.Item().AlignCenter().Text(_issuer.RazonSocial).FontSize(7);
                    header.Item().AlignCenter().Text($"RUC: {_issuer.Ruc}").FontSize(7);
                    header.Item().AlignCenter().Text(_issuer.Direccion).FontSize(6);
                    header.Item().AlignCenter().Text($"{_issuer.Distrito} - {_issuer.Provincia} - {_issuer.Departamento}").FontSize(6);
                    header.Item().AlignCenter().Text($"Tel: {_issuer.Telefono}").FontSize(6);
                    header.Item().PaddingVertical(4).LineHorizontal(1).LineColor(Colors.Black);
                    header.Item().AlignCenter().Text(tipo).Bold().FontSize(8);
                    header.Item().AlignCenter().Text(comprobante.NumeroCompleto).Bold().FontSize(9);
                });

                page.Content().PaddingVertical(3).Column(content =>
                {
                    content.Item().Text($"Fecha de emisión: {comprobante.FechaEmision:dd/MM/yyyy HH:mm}");
                    content.Item().Text($"Cliente: {venta.ClienteNombre}");
                    content.Item().Text($"Documento: {venta.ClienteTipoDoc.ToCode()} {venta.ClienteNumeroDoc ?? "-"}");
                    content.Item().Text($"Cajero: {venta.CajeroId}");
                    content.Item().PaddingVertical(3).LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);

                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.ConstantColumn(14);
                            columns.ConstantColumn(28);
                            columns.ConstantColumn(32);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Descripción").Bold().FontSize(6);
                            header.Cell().AlignCenter().Text("Cant.").Bold().FontSize(6);
                            header.Cell().AlignRight().Text("P. Unit.").Bold().FontSize(6);
                            header.Cell().AlignRight().Text("Importe").Bold().FontSize(6);
                        });

                        foreach (var detalle in venta.Detalles)
                        {
                            table.Cell().Text(detalle.ProductoNombre).FontSize(6);
                            table.Cell().AlignCenter().Text(detalle.Cantidad.ToString()).FontSize(6);
                            table.Cell().AlignRight().Text(detalle.PrecioUnitario.ToString("0.00")).FontSize(6);
                            table.Cell().AlignRight().Text(detalle.SubtotalItem.ToString("0.00")).FontSize(6);
                        }
                    });

                    content.Item().PaddingVertical(3).LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);

                    content.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Op. Gravada");
                        row.ConstantItem(45).AlignRight().Text($"S/ {venta.Subtotal:0.00}");
                    });
                    content.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Descuentos");
                        row.ConstantItem(45).AlignRight().Text($"S/ {venta.DescuentoTotal:0.00}");
                    });
                    content.Item().Row(row =>
                    {
                        row.RelativeItem().Text("IGV (18%)");
                        row.ConstantItem(45).AlignRight().Text($"S/ {venta.Igv:0.00}");
                    });
                    content.Item().PaddingTop(2).Row(row =>
                    {
                        row.RelativeItem().Text("TOTAL A PAGAR").Bold();
                        row.ConstantItem(45).AlignRight().Text($"S/ {venta.Total:0.00}").Bold();
                    });

                    content.Item().PaddingTop(3).Text($"Pago: {DescribeMedioPago(venta.MedioPago)}");
                    if (venta.MedioPago == MedioPago.Efectivo)
                    {
                        content.Item().Text($"Recibido: S/ {venta.MontoRecibido:0.00}");
                        content.Item().Text($"Vuelto: S/ {venta.Vuelto:0.00}");
                    }

                    content.Item().PaddingVertical(4).AlignCenter().Width(32, Unit.Millimetre).Image(qrImage);
                    content.Item().AlignCenter().Text("Escanea el QR para validar el comprobante").FontSize(5.5f);
                    content.Item().PaddingTop(2).Text($"Resumen SHA-256: {comprobante.XmlDigestValue}").FontSize(5);
                    content.Item().Text($"Estado SUNAT: {comprobante.EstadoSunat.ToCode()}").FontSize(6);
                });

                page.Footer().Column(footer =>
                {
                    footer.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);
                    footer.Item().AlignCenter().PaddingTop(2)
                        .Text("Representación impresa de la factura electrónica. Consulte su validez en www.sunat.gob.pe")
                        .FontSize(5);
                    footer.Item().AlignCenter().Text($"Tel: {_issuer.Telefono} · {_issuer.Email}").FontSize(5);
                });
            });
        }).GeneratePdf();
    }

    private static byte[] BuildQrImage(string qrData)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.M);
        using var qrCode = new PngByteQRCode(data);
        return qrCode.GetGraphic(8);
    }

    private static string DescribeMedioPago(MedioPago medioPago) => medioPago switch
    {
        MedioPago.Efectivo => "Efectivo",
        MedioPago.TarjetaPOS => "Tarjeta POS",
        MedioPago.BilleteraDigital => "Billetera digital (Yape/Plin)",
        _ => medioPago.ToCode()
    };
}
