using MsCommercial.Application.DTOs;

namespace MsCommercial.Application.Interfaces;

public interface IInvoiceService
{
    Task<ComprobanteFileDto> GetPdfAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
    Task<ComprobanteFileDto> GetXmlAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
    Task<ComprobanteFileDto> GetQrAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
    Task<ComprobanteDto> RetrySunatAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
}
