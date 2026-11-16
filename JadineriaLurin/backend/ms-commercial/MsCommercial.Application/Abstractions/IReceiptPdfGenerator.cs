using MsCommercial.Domain.Entities;

namespace MsCommercial.Application.Abstractions;

/// <summary>Comprobante PDF (ticket térmico 80 mm) con QR y resumen hash.</summary>
public interface IReceiptPdfGenerator
{
    byte[] Generate(Venta venta, Comprobante comprobante);
}

/// <summary>Almacenamiento de los tickets PDF generados.</summary>
public interface IReceiptStorage
{
    Task<string> SaveAsync(Guid comprobanteId, byte[] content, CancellationToken cancellationToken = default);

    Task<byte[]?> ReadAsync(Guid comprobanteId, CancellationToken cancellationToken = default);
}
