namespace MsInventory.Application.Abstractions;

/// <summary>
/// Transacción atómica del modelo físico. La infraestructura la implementa con
/// la misma instancia de DbContext usada por el repositorio (scoped).
/// </summary>
public interface IInventoryUnitOfWork : IAsyncDisposable
{
    Task BeginAsync(CancellationToken cancellationToken = default);
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
