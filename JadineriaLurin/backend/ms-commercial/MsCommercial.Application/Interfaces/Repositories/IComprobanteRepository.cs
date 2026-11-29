using MsCommercial.Domain.Entities;

namespace MsCommercial.Application.Interfaces.Repositories;

public interface IComprobanteRepository
{
    Task AddAsync(Comprobante comprobante, CancellationToken cancellationToken = default);
    Task<Comprobante?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Comprobante asociado a una venta (para reconstruir el detalle idempotente).</summary>
    Task<Comprobante?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default);

    /// <summary>Incrementa y devuelve el correlativo de la serie de forma atómica.</summary>
    Task<int> GetNextCorrelativoAsync(string serie, CancellationToken cancellationToken = default);

    /// <summary>
    /// Comprobantes en contingencia cuya ventana de reintento venció. Las filas
    /// se reclaman con FOR UPDATE SKIP LOCKED para que dos réplicas no reenvíen
    /// el mismo documento. Se incluye la venta porque el reenvío usa su XML original.
    /// </summary>
    Task<IReadOnlyList<Comprobante>> ListPendingSunatRetryAsync(CancellationToken cancellationToken = default);

    /// <summary>PDF no generado tras una aceptación de SUNAT (fallo de almacenamiento).</summary>
    Task<IReadOnlyList<Comprobante>> ListPendingPdfAsync(CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
