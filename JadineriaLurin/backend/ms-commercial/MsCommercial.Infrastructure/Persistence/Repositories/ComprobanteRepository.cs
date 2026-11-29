using Microsoft.EntityFrameworkCore;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Persistence.Repositories;

public sealed class ComprobanteRepository : IComprobanteRepository
{
    private readonly CommercialDbContext _dbContext;

    public ComprobanteRepository(CommercialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Comprobante comprobante, CancellationToken cancellationToken = default) =>
        await _dbContext.Comprobantes.AddAsync(comprobante, cancellationToken);

    public Task<Comprobante?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Comprobantes
            .Include(comprobante => comprobante.Venta)
            .ThenInclude(venta => venta!.Detalles)
            .FirstOrDefaultAsync(comprobante => comprobante.Id == id, cancellationToken);

    public Task<Comprobante?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default) =>
        _dbContext.Comprobantes
            .AsNoTracking()
            .FirstOrDefaultAsync(comprobante => comprobante.VentaId == ventaId, cancellationToken);

    public async Task<int> GetNextCorrelativoAsync(string serie, CancellationToken cancellationToken = default)
    {
        var serieNormalizada = (serie ?? string.Empty).Trim().ToUpperInvariant();

        // Upsert atómico: crea la serie en 1 o incrementa la existente.
        var rows = await _dbContext.Database
            .SqlQuery<int>($"""
                INSERT INTO commercial.invoice_series AS s (series, last_number)
                VALUES ({serieNormalizada}, 1)
                ON CONFLICT (series) DO UPDATE SET last_number = s.last_number + 1
                RETURNING last_number AS "Value"
                """)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            throw new InvalidOperationException($"No se pudo incrementar el correlativo de la serie '{serieNormalizada}'.");

        return rows[0];
    }

    public async Task<IReadOnlyList<Comprobante>> ListPendingSunatRetryAsync(
        CancellationToken cancellationToken = default)
    {
        var ahora = DateTime.UtcNow;

        // SKIP LOCKED reparte el trabajo entre réplicas sin bloquearlas entre sí.
        var reclamados = await _dbContext.Comprobantes
            .FromSqlInterpolated($"""
                SELECT i.* FROM commercial.invoices AS i
                WHERE i.sunat_status = {"EnContingencia"}
                  AND i.next_sunat_retry_at IS NOT NULL
                  AND i.next_sunat_retry_at <= {ahora}
                ORDER BY i.next_sunat_retry_at
                LIMIT 50
                FOR UPDATE OF i SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        if (reclamados.Count == 0)
            return [];

        var ids = reclamados.Select(comprobante => comprobante.Id).ToList();

        // La segunda consulta hidrata Venta/Detalles sobre las mismas entidades
        // tracking devueltas por FROM SQL, así que los cambios se persisten.
        return await _dbContext.Comprobantes
            .Where(comprobante => ids.Contains(comprobante.Id))
            .Include(comprobante => comprobante.Venta)
            .ThenInclude(venta => venta!.Detalles)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Comprobante>> ListPendingPdfAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Comprobantes
            .Where(comprobante =>
                (comprobante.PdfUrl == null || comprobante.PdfUrl == string.Empty) &&
                comprobante.EstadoSunat == EstadoSunat.Aceptado &&
                comprobante.XmlContent != string.Empty)
            .Include(comprobante => comprobante.Venta)
            .ThenInclude(venta => venta!.Detalles)
            .ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
