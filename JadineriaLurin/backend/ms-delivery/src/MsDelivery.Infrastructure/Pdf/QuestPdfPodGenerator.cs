using MsDelivery.Application.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MsDelivery.Infrastructure.Pdf;

/// <summary>Genera la constancia de entrega (POD) usando QuestPDF.</summary>
public sealed class QuestPdfPodGenerator : IPodPdfGenerator
{
    static QuestPdfPodGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(PodPdfData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(11).FontColor(Colors.Grey.Darken4));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(column =>
                    {
                        column.Item().Text("JARDINERÍA LURÍN SMART").FontSize(16).SemiBold().FontColor(Colors.Green.Darken2);
                        column.Item().Text("Constancia de entrega - última milla").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.ConstantItem(180).AlignRight().Column(column =>
                    {
                        column.Item().Text("CÓDIGO DE CONSTANCIA").FontSize(8).FontColor(Colors.Grey.Darken1);
                        column.Item().Text(data.CodigoConstancia).FontSize(12).SemiBold();
                    });
                });

                page.Content().PaddingTop(20).Column(column =>
                {
                    column.Spacing(12);

                    column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(12).Column(details =>
                    {
                        details.Spacing(6);
                        AddField(details, "Cliente", data.ClienteNombre);
                        AddField(details, "Teléfono", data.ClienteTelefono);
                        AddField(details, "Dirección de entrega", data.DireccionEntrega);
                        AddField(details, "Distrito", data.Distrito);
                        AddField(details, "Venta asociada", data.VentaId.ToString());
                        AddField(details, "Fecha y hora de entrega", data.FechaEntrega.ToString("dd/MM/yyyy HH:mm"));
                        AddField(details, "Geolocalización", $"{data.Latitud:F6}, {data.Longitud:F6}");
                        if (!string.IsNullOrWhiteSpace(data.Observaciones))
                        {
                            AddField(details, "Observaciones", data.Observaciones);
                        }
                    });

                    column.Item().Text("Firma del cliente").SemiBold();
                    column.Item().Height(80).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(6)
                        .Image(Image.FromBinaryData(data.FirmaCliente)).FitArea();

                    column.Item().Text("Foto de evidencia").SemiBold();
                    column.Item().MaxHeight(220).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(6)
                        .Image(Image.FromBinaryData(data.FotoEvidencia)).FitWidth();
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Documento generado digitalmente por ms-delivery el ").FontSize(8).FontColor(Colors.Grey.Darken1);
                    text.Span(DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm 'UTC'")).FontSize(8).FontColor(Colors.Grey.Darken1);
                });
            });
        }).GeneratePdf();
    }

    private static void AddField(ColumnDescriptor column, string label, string value)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(150).Text(label).SemiBold().FontColor(Colors.Grey.Darken2);
            row.RelativeItem().Text(value ?? string.Empty);
        });
    }
}
