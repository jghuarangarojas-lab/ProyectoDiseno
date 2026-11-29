using MsCommercial.Application.Abstractions;

namespace MsCommercial.Tests.Fakes;

/// <summary>
/// Fábrica que entrega una transacción nueva por intento de venta, igual que el
/// scope de EF en producción (importante para el test de doble clic concurrente).
/// </summary>
public sealed class FakeSaleTransactionFactory : ISaleTransactionFactory
{
    private readonly InMemoryVentaRepository _ventas;
    private readonly InMemoryComprobanteRepository _comprobantes;

    public FakeSaleTransactionFactory(
        InMemoryVentaRepository ventas,
        InMemoryComprobanteRepository comprobantes)
    {
        _ventas = ventas;
        _comprobantes = comprobantes;
    }

    public ISaleTransaction Create() => new FakeSaleTransaction(_ventas, _comprobantes);
}

/// <summary>
/// Simula el rollback de EF sobre los repositorios en memoria: restaura las
/// ventas, los comprobantes y el contador de correlativos.
/// </summary>
public sealed class FakeSaleTransaction : ISaleTransaction
{
    private readonly InMemoryVentaRepository _ventas;
    private readonly InMemoryComprobanteRepository _comprobantes;
    private InMemoryVentaRepository.VentaSnapshot? _ventasSnapshot;
    private InMemoryComprobanteRepository.ComprobanteSnapshot? _comprobantesSnapshot;

    public FakeSaleTransaction(
        InMemoryVentaRepository ventas,
        InMemoryComprobanteRepository comprobantes)
    {
        _ventas = ventas;
        _comprobantes = comprobantes;
    }

    public int Commits { get; private set; }
    public int Rollbacks { get; private set; }

    public Task BeginAsync(CancellationToken cancellationToken = default)
    {
        _ventasSnapshot = _ventas.Snapshot();
        _comprobantesSnapshot = _comprobantes.Snapshot();
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        Commits++;
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_ventasSnapshot is not null)
            _ventas.Restore(_ventasSnapshot);

        if (_comprobantesSnapshot is not null)
            _comprobantes.Restore(_comprobantesSnapshot);

        Rollbacks++;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
