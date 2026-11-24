namespace Irrigation.Application.Interfaces.Repositories;

public interface IIrrigationUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
