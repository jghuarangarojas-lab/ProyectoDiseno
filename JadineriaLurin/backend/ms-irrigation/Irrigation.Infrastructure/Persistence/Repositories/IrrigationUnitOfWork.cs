using Irrigation.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Irrigation.Infrastructure.Persistence.Repositories;

public sealed class IrrigationUnitOfWork : IIrrigationUnitOfWork
{
    private readonly IrrigationDbContext _dbContext;

    public IrrigationUnitOfWork(IrrigationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IIrrigationTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new IrrigationTransaction(transaction);
    }

    private sealed class IrrigationTransaction : IIrrigationTransaction
    {
        private readonly IDbContextTransaction _transaction;

        public IrrigationTransaction(IDbContextTransaction transaction)
        {
            _transaction = transaction;
        }

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            _transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
