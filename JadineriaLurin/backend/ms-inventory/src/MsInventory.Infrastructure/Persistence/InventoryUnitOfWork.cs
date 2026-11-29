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

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        var transaction = _transaction
            ?? throw new InvalidOperationException("No hay una transacción activa.");

        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            // Se libera aquí para permitir otra operación en el mismo scope.
            _transaction = null;
            await transaction.DisposeAsync();
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        var transaction = _transaction;
        if (transaction is null)
            return;

        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            _transaction = null;
            await transaction.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }
}
