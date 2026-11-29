namespace MsCommercial.Application.Abstractions;

/// <summary>
/// Transacción de la venta. Aísla Application de EF Core: el claim temprano de
/// <c>sale_code</c>, la reserva del correlativo SUNAT y el commit deben ser
/// atómicos para que un perdedor de carrera no gaste un número de comprobante.
/// </summary>
public interface ISaleTransaction : IAsyncDisposable
{
    Task BeginAsync(CancellationToken cancellationToken = default);
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}

/// <summary>Una transacción nueva por intento de venta (nunca compartida).</summary>
public interface ISaleTransactionFactory
{
    ISaleTransaction Create();
}

/// <summary>Transacción ficticia para pruebas unitarias sin base de datos.</summary>
public sealed class NoOpSaleTransaction : ISaleTransaction
{
    public Task BeginAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public sealed class NoOpSaleTransactionFactory : ISaleTransactionFactory
{
    public ISaleTransaction Create() => new NoOpSaleTransaction();
}
