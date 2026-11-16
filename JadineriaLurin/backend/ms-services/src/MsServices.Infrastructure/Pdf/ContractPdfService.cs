using System.Globalization;
using Microsoft.Extensions.Options;
using MsServices.Application.Abstractions;
using MsServices.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MsServices.Infrastructure.Pdf;

/// <summary>
/// Genera el contrato formal en PDF con QuestPDF, incrustando los datos del
/// proyecto, el cronograma de cuotas personalizadas y la firma del cliente.
/// </summary>
public sealed class ContractPdfService : IContractPdfService
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-PE");

    private readonly ContractPdfOptions _options;

    static ContractPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public ContractPdfService(IOptions<ContractPdfOptions> options)
    {
        _options = options.Value;
    }

    public Task<byte[]> GenerateAsync(
        ProyectoPaisajismo proyecto,
        byte[] firmaCliente,
        string? firmadoPor,
        CancellationToken cancellationToken = default)
    {
        var generatedAt = DateTime.UtcNow;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(34);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9).FontColor(Colors.Grey.Darken4));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(company =>
                        {
                            company.Item().Text(_options.CompanyName).FontSize(15).Bold().FontColor(Colors.Green.Darken2);
                            company.Item().Text($"RUC {_options.CompanyRuc}").FontSize(8);
                            company.Item().Text(_options.CompanyAddress).FontSize(8);
                            company.Item().Text(_options.ContactEmail).FontSize(8);
                        });

                        row.ConstantItem(150).AlignRight().Column(reference =>
                        {
                            reference.Item().Text("CONTRATO DE SERVICIO").FontSize(9).Bold();
                            reference.Item().Text(proyecto.CodigoProyecto).FontSize(10).Bold().FontColor(Colors.Green.Darken2);
                            reference.Item().Text(generatedAt.ToString("dd/MM/yyyy HH:mm 'UTC'", Culture)).FontSize(8);
                        });
                    });

                    header.Item().PaddingTop(10).LineHorizontal(1.5f).LineColor(Colors.Green.Darken1);
                });

                page.Content().PaddingVertical(12).Column(column =>
                {
                    column.Spacing(7);

                    column.Item().AlignCenter().Text("CONTRATO DE DISEÑO, EJECUCIÓN Y MANTENIMIENTO DE PAISAJISMO")
                        .FontSize(13).Bold();

                    column.Item().PaddingTop(4).Text(text =>
                    {
                        text.Span("Conste por el presente documento el contrato celebrado entre ").Bold();
                        text.Span(_options.CompanyName).Bold().FontColor(Colors.Green.Darken2);
                        text.Span(" (en adelante, EL PRESTADOR) y el cliente identificado con el ID ");
                        text.Span(proyecto.ClienteId.ToString()).Bold();
                        text.Span(" (en adelante, EL CLIENTE), bajo las cláusulas siguientes.");
                    });

                    column.Item().Element(c => SectionTitle(c, "1. Datos del proyecto"));
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.1f);
                            columns.RelativeColumn(2.2f);
                        });

                        InfoRow(table, "Proyecto", proyecto.NombreProyecto);
                        InfoRow(table, "Código", proyecto.CodigoProyecto);
                        InfoRow(table, "Dirección de obra", proyecto.DireccionObra);
                        InfoRow(table, "Requerimiento", proyecto.DescripcionRequerimiento);
                        InfoRow(table, "Propuesta técnica", proyecto.DescripcionTecnica ?? "—");
                        InfoRow(table, "Presupuesto total", $"S/ {proyecto.PresupuestoTotal.ToString("N2", Culture)}");
                    });

                    column.Item().Element(c => SectionTitle(c, "2. Objeto y alcance"));
                    column.Item().Text(
                        "EL PRESTADOR se obliga a ejecutar los trabajos de paisajismo, instalación y mantenimiento " +
                        "descritos en la propuesta técnica aprobada por EL CLIENTE, cumpliendo las normas de seguridad, " +
                        "protección ambiental y las especificaciones acordadas durante la visita técnica.");

                    column.Item().Element(c => SectionTitle(c, "3. Cronograma de pagos personalizado"));
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(24);
                            columns.RelativeColumn(3.2f);
                            columns.RelativeColumn(1.4f);
                            columns.RelativeColumn(1.2f);
                        });

                        table.Header(header =>
                        {
                            HeaderCell(header, "N°");
                            HeaderCell(header, "Concepto");
                            HeaderCell(header, "Vencimiento");
                            HeaderCell(header, "Monto", alignRight: true);
                        });

                        foreach (var cuota in proyecto.Cuotas.OrderBy(c => c.NumeroCuota))
                        {
                            BodyCell(table, cuota.NumeroCuota.ToString());
                            BodyCell(table, cuota.Concepto);
                            BodyCell(table, cuota.FechaVencimiento.ToString("dd/MM/yyyy", Culture));
                            BodyCell(table, $"S/ {cuota.Monto.ToString("N2", Culture)}", alignRight: true);
                        }

                        table.Cell().ColumnSpan(3).Element(TotalCell).Text("TOTAL").Bold().AlignRight();
                        table.Cell().Element(TotalCell)
                            .Text($"S/ {proyecto.Cuotas.Sum(c => c.Monto).ToString("N2", Culture)}")
                            .Bold().AlignRight();
                    });

                    column.Item().Element(c => SectionTitle(c, "4. Conformidad y firma digital"));
                    column.Item().Text(
                        "EL CLIENTE declara haber revisado el diseño, el presupuesto y el cronograma de pagos, " +
                        "y otorga su conformidad mediante firma digital manuscrita capturada en dispositivo táctil. " +
                        "La firma, la dirección IP y las coordenadas GPS registradas forman parte de la evidencia " +
                        "electrónica del presente contrato.");

                    column.Item().PaddingTop(8).Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(signature =>
                        {
                            signature.Item().Text("FIRMA DEL CLIENTE").FontSize(8).Bold();
                            signature.Item().PaddingTop(4).Height(82).Image(firmaCliente).FitArea();
                            signature.Item().PaddingTop(2).Text(firmadoPor ?? "Cliente").FontSize(8);
                            signature.Item().Text($"Firmado el {generatedAt:dd/MM/yyyy HH:mm} UTC").FontSize(7);
                        });

                        row.ConstantItem(12);

                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(company =>
                        {
                            company.Item().Text("POR EL PRESTADOR").FontSize(8).Bold();
                            company.Item().PaddingTop(48).Text(_options.CompanyName).FontSize(9).Bold();
                            company.Item().Text($"RUC {_options.CompanyRuc}").FontSize(7);
                            company.Item().Text("Representante legal").FontSize(7);
                        });
                    });
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text(
                        $"{proyecto.CodigoProyecto} · Documento generado electrónicamente por Jardinería Lurín Smart")
                        .FontSize(7).FontColor(Colors.Grey.Medium);

                    row.ConstantItem(80).AlignRight().Text(text =>
                    {
                        text.DefaultTextStyle(x => x.FontSize(7).FontColor(Colors.Grey.Medium));
                        text.Span("Página ");
                        text.CurrentPageNumber();
                        text.Span(" de ");
                        text.TotalPages();
                    });
                });
            });
        });

        return Task.FromResult(document.GeneratePdf());
    }

    private static void SectionTitle(IContainer container, string title) =>
        container.PaddingTop(4).BorderBottom(1).BorderColor(Colors.Green.Lighten1)
            .PaddingBottom(2).Text(title).FontSize(10).Bold().FontColor(Colors.Green.Darken2);

    private static void InfoRow(TableDescriptor table, string label, string value)
    {
        table.Cell().Element(LabelCell).Text(label).Bold();
        table.Cell().Element(BodyCellContainer).Text(value);
    }

    private static void HeaderCell(TableCellDescriptor table, string text, bool alignRight = false)
    {
        var cell = table.Cell().Background(Colors.Green.Lighten4).BorderBottom(1)
            .BorderColor(Colors.Green.Lighten1).Padding(4);
        var descriptor = cell.Text(text).Bold().FontSize(8);
        if (alignRight)
            descriptor.AlignRight();
    }

    private static void BodyCell(TableDescriptor table, string text, bool alignRight = false)
    {
        var descriptor = table.Cell().Element(BodyCellContainer).Text(text).FontSize(8);
        if (alignRight)
            descriptor.AlignRight();
    }

    private static IContainer LabelCell(IContainer container) =>
        container.Background(Colors.Grey.Lighten4).Padding(4).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2);

    private static IContainer BodyCellContainer(IContainer container) =>
        container.Padding(4).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2);

    private static IContainer TotalCell(IContainer container) =>
        container.Background(Colors.Green.Lighten5).Padding(4).BorderTop(1).BorderColor(Colors.Green.Lighten2);
}
