using System.Text;
using Microsoft.Extensions.Logging;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Application.Mapping;
using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Application.Services;

public sealed class InvoiceService : IInvoiceService
{
    private readonly IComprobanteRepository _comprobanteRepository;
    private readonly IVentaRepository _ventaRepository;
    private readonly ISunatBillingService _sunat;
    private readonly IReceiptPdfGenerator _pdfGenerator;
    private readonly IReceiptStorage _receiptStorage;
    private readonly IQrCodeGenerator _qrCodeGenerator;
    private readonly ILogger<InvoiceService> _logger;

    public InvoiceService(
        IComprobanteRepository comprobanteRepository,
        IVentaRepository ventaRepository,
        ISunatBillingService sunat,
        IReceiptPdfGenerator pdfGenerator,
        IReceiptStorage receiptStorage,
        IQrCodeGenerator qrCodeGenerator,
        ILogger<InvoiceService> logger)
    {
        _comprobanteRepository = comprobanteRepository;
        _ventaRepository = ventaRepository;
        _sunat = sunat;
        _pdfGenerator = pdfGenerator;
        _receiptStorage = receiptStorage;
        _qrCodeGenerator = qrCodeGenerator;
        _logger = logger;
    }

    public async Task<ComprobanteFileDto> GetPdfAsync(Guid comprobanteId, CancellationToken cancellationToken = default)
    {
        var (comprobante, venta) = await LoadAsync(comprobanteId, cancellationToken);

        var content = await _receiptStorage.ReadAsync(comprobante.Id, cancellationToken);
        if (content is null || content.Length == 0)
        {
            content = _pdfGenerator.Generate(venta, comprobante);
            await _receiptStorage.SaveAsync(comprobante.Id, content, cancellationToken);
        }

        return new ComprobanteFileDto(content, $"{comprobante.NumeroCompleto}.pdf", "application/pdf");
    }

    public async Task<ComprobanteFileDto> GetXmlAsync(Guid comprobanteId, CancellationToken cancellationToken = default)
    {
        var (comprobante, _) = await LoadAsync(comprobanteId, cancellationToken);

        if (string.IsNullOrWhiteSpace(comprobante.XmlContent))
            throw new ComprobanteInvalidoException("El comprobante aún no tiene XML UBL 2.1 generado.");

        var content = Encoding.UTF8.GetBytes(comprobante.XmlContent);
        return new ComprobanteFileDto(content, $"{comprobante.NumeroCompleto}.xml", "application/xml");
    }

    public async Task<ComprobanteFileDto> GetQrAsync(Guid comprobanteId, CancellationToken cancellationToken = default)
    {
        var (comprobante, _) = await LoadAsync(comprobanteId, cancellationToken);

        if (string.IsNullOrWhiteSpace(comprobante.QrData))
            throw new ComprobanteInvalidoException("El comprobante aún no tiene datos para el código QR.");

        var content = _qrCodeGenerator.Generate(comprobante.QrData);
        return new ComprobanteFileDto(content, $"{comprobante.NumeroCompleto}-qr.png", "image/png");
    }

    public async Task<ComprobanteDto> RetrySunatAsync(Guid comprobanteId, CancellationToken cancellationToken = default)
    {
        var (comprobante, venta) = await LoadAsync(comprobanteId, cancellationToken);

        comprobante.ReabrirParaReintento();

        SunatSendResult result;
        try
        {
            result = await _sunat.SendAsync(comprobante, venta, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reintento SUNAT falló para {Comprobante}.", comprobante.NumeroCompleto);
            result = new SunatSendResult(
                EstadoSunat.EnContingencia,
                "SUNAT sigue sin responder. El comprobante permanece en contingencia.",
                true);
        }

        switch (result.Estado)
        {
            case EstadoSunat.Aceptado:
                comprobante.MarcarAceptado(result.CdrResponse);
                break;

            case EstadoSunat.Rechazado:
                comprobante.MarcarRechazado(result.CdrResponse);
                break;

            default:
                comprobante.MarcarContingencia(result.CdrResponse);
                break;
        }

        await _comprobanteRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Reenvío SUNAT de {Comprobante}: {Estado}.",
            comprobante.NumeroCompleto, comprobante.EstadoSunat.ToCode());

        return CommercialMappings.MapComprobante(comprobante);
    }

    private async Task<(Domain.Entities.Comprobante Comprobante, Domain.Entities.Venta Venta)> LoadAsync(
        Guid comprobanteId,
        CancellationToken cancellationToken)
    {
        var comprobante = await _comprobanteRepository.GetByIdAsync(comprobanteId, cancellationToken)
            ?? throw new ComprobanteNotFoundException(comprobanteId);

        var venta = comprobante.Venta
            ?? await _ventaRepository.GetByIdAsync(comprobante.VentaId, cancellationToken)
            ?? throw new VentaNotFoundException(comprobante.VentaId);

        return (comprobante, venta);
    }
}
