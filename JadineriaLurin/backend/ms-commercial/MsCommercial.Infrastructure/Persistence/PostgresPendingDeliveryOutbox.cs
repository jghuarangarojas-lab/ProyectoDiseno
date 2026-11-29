using Microsoft.EntityFrameworkCore;
using MsCommercial.Application.Abstractions;

namespace MsCommercial.Infrastructure.Persistence;

/// <summary>
/// Outbox en PostgreSQL. El recibo se graba con el mismo DbContext y la misma
/// transacción de la venta: si la escritura falla, la venta se revierte; si dos
/// réplicas usan la misma Idempotency-Key, el índice único decide el ganador.
/// </summary>
public sealed class PostgresPendingDeliveryOutbox : IPendingDeliveryOutbox
{
    private readonly CommercialDbContext _dbContext;

    public PostgresPendingDeliveryOutbox(CommercialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SaveAsync(PendingDeliveryRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        var actual = await _dbContext.IdempotencyReceipts
            .FirstOrDefaultAsync(item => item.VentaId == record.VentaId, cancellationToken);

        if (actual is null)
        {
            actual = new PendingDeliveryRecord { VentaId = record.VentaId };
            _dbContext.IdempotencyReceipts.Add(actual);
        }

        actual.IdempotencyKey = record.IdempotencyKey;
        actual.PayloadHash = record.PayloadHash;
        actual.EstadoVenta = record.EstadoVenta;
        actual.DeliveryRequest = record.DeliveryRequest;
        actual.DeliveryError = record.DeliveryError;
        actual.DeliveryOrderId = record.DeliveryOrderId;
        actual.Attempts = record.Attempts;
        actual.NextAttemptAtUtc = record.NextAttemptAtUtc;
        actual.UpdatedAtUtc = record.UpdatedAtUtc == default ? DateTime.UtcNow : record.UpdatedAtUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PendingDeliveryRecord>> ListAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.IdempotencyReceipts
            .AsNoTracking()
            .OrderBy(item => item.NextAttemptAtUtc)
            .ToListAsync(cancellationToken);

    public Task<PendingDeliveryRecord?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default) =>
        _dbContext.IdempotencyReceipts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.VentaId == ventaId, cancellationToken);

    public Task<PendingDeliveryRecord?> GetByIdempotencyKeyAsync(string key, CancellationToken cancellationToken = default) =>
        _dbContext.IdempotencyReceipts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.IdempotencyKey == key, cancellationToken);

    public async Task RemoveAsync(Guid ventaId, CancellationToken cancellationToken = default)
    {
        var actual = await _dbContext.IdempotencyReceipts
            .FirstOrDefaultAsync(item => item.VentaId == ventaId, cancellationToken);

        if (actual is null)
            return;

        _dbContext.IdempotencyReceipts.Remove(actual);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
