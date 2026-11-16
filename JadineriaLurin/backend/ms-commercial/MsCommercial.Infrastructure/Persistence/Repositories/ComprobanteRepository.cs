using Microsoft.EntityFrameworkCore;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Domain.Entities;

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

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
