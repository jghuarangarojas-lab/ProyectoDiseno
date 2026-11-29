using MsCommercial.Application.DTOs;

namespace MsCommercial.Application.Interfaces;

public interface IInvoiceService
{
    Task<ComprobanteFileDto> GetPdfAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
    Task<ComprobanteFileDto> GetXmlAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
    Task<ComprobanteFileDto> GetQrAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
    Task<ComprobanteDto> RetrySunatAsync(Guid comprobanteId, CancellationToken cancellationToken = default);

    /// <summary>Reenvía automáticamente los comprobantes cuya ventana venció. Devuelve cuántos se procesaron.</summary>
    Task<int> RetryPendingSunatAsync(CancellationToken cancellationToken = default);

    /// <summary>Regenera los PDF que no se pudieron almacenar tras aceptar SUNAT.</summary>
    Task<int> RetryPendingPdfAsync(CancellationToken cancellationToken = default);
}
