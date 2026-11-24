using Microsoft.EntityFrameworkCore.Storage;
using MsInventory.Application.Abstractions;

namespace MsInventory.Infrastructure.Persistence;

public sealed class InventoryUnitOfWork : IInventoryUnitOfWork
{
    private readonly InventoryDbContext _db;
    private IDbContextTransaction? _transaction;

    public InventoryUnitOfWork(InventoryDbContext db)
    {
        _db = db;
    }

    public async Task BeginAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
            throw new InvalidOperationException("Ya existe una transacción activa en este ámbito.");

        _transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("No hay una transacción activa.");

        return _transaction.CommitAsync(cancellationToken);
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default) =>
        _transaction?.RollbackAsync(cancellationToken) ?? Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }
}
