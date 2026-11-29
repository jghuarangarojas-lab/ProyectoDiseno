using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MsCommercial.Application.Abstractions;

namespace MsCommercial.Infrastructure.Persistence;

/// <summary>
/// Envuelve la transacción del DbContext. El upsert de invoice_series se ejecuta
/// con SQL raw sobre la misma conexión, así que participa de esta transacción.
/// </summary>
public sealed class EfSaleTransaction : ISaleTransaction
{
    private readonly CommercialDbContext _dbContext;
    private IDbContextTransaction? _transaction;

    public EfSaleTransaction(CommercialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task BeginAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
            throw new InvalidOperationException("La transacción de la venta ya está iniciada.");

        _transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public Task CommitAsync(CancellationToken cancellationToken = default) =>
        (_transaction ?? throw new InvalidOperationException("La transacción de la venta no está iniciada."))
            .CommitAsync(cancellationToken);

    public Task RollbackAsync(CancellationToken cancellationToken = default) =>
        _transaction is null
            ? Task.CompletedTask
            : _transaction.RollbackAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (_transaction is null)
            return;

        await _transaction.DisposeAsync();
        _transaction = null;
    }
}

public sealed class EfSaleTransactionFactory : ISaleTransactionFactory
{
    private readonly CommercialDbContext _dbContext;

    public EfSaleTransactionFactory(CommercialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public ISaleTransaction Create() => new EfSaleTransaction(_dbContext);
}
