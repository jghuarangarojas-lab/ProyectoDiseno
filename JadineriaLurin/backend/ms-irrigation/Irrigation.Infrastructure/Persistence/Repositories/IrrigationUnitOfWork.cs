using Irrigation.Application.Interfaces.Repositories;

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
}
