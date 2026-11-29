using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Tests.Fakes;

public sealed class InMemoryVentaRepository : IVentaRepository
{
    private readonly Dictionary<Guid, Venta> _byId = new();
    private readonly Dictionary<string, Venta> _byCodigo = new(StringComparer.Ordinal);

    public int SaveCount { get; private set; }
    public int Count => _byId.Count;

    /// <summary>Simula el índice único de sale_code en el siguiente SaveChanges.</summary>
    public bool ConflictoUnicoEnSiguienteSave { get; set; }

    public sealed record VentaSnapshot(
        Dictionary<Guid, Venta> ById,
        Dictionary<string, Venta> ByCodigo,
        int SaveCount);

    public VentaSnapshot Snapshot() => new(
        new Dictionary<Guid, Venta>(_byId),
        new Dictionary<string, Venta>(_byCodigo, StringComparer.Ordinal),
        SaveCount);

    public void Restore(VentaSnapshot snapshot)
    {
        _byId.Clear();
        foreach (var (id, venta) in snapshot.ById)
            _byId[id] = venta;

        _byCodigo.Clear();
        foreach (var (codigo, venta) in snapshot.ByCodigo)
            _byCodigo[codigo] = venta;

        SaveCount = snapshot.SaveCount;
    }

    public Task AddAsync(Venta venta, CancellationToken cancellationToken = default)
    {
        _byId[venta.Id] = venta;
        _byCodigo[venta.CodigoVenta] = venta;
        return Task.CompletedTask;
    }

    public Task<Venta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_byId.GetValueOrDefault(id));

    public Task<Venta?> GetByCodigoAsync(string codigoVenta, CancellationToken cancellationToken = default) =>
        Task.FromResult(_byCodigo.GetValueOrDefault(codigoVenta));

    public Task<IReadOnlyList<Venta>> QueryAsync(VentaQuery query, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Venta>>(_byId.Values.OrderByDescending(v => v.FechaVenta).ToList());

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        if (ConflictoUnicoEnSiguienteSave)
        {
            ConflictoUnicoEnSiguienteSave = false;
            throw new InvalidOperationException(
                "23505: duplicate key value violates unique constraint \"ix_sales_sale_code\"");
        }

        return Task.CompletedTask;
    }
}

public sealed class InMemoryComprobanteRepository : IComprobanteRepository
{
    private readonly Dictionary<Guid, Comprobante> _byId = new();
    private readonly Dictionary<Guid, Comprobante> _byVenta = new();
    private int _correlativo;

    public int CorrelativosConsumidos => _correlativo;
    public int Count => _byId.Count;

    public sealed record ComprobanteSnapshot(
        Dictionary<Guid, Comprobante> ById,
        Dictionary<Guid, Comprobante> ByVenta,
        int Correlativo);

    public ComprobanteSnapshot Snapshot() => new(
        new Dictionary<Guid, Comprobante>(_byId),
        new Dictionary<Guid, Comprobante>(_byVenta),
        _correlativo);

    public void Restore(ComprobanteSnapshot snapshot)
    {
        _byId.Clear();
        foreach (var (id, comprobante) in snapshot.ById)
            _byId[id] = comprobante;

        _byVenta.Clear();
        foreach (var (ventaId, comprobante) in snapshot.ByVenta)
            _byVenta[ventaId] = comprobante;

        _correlativo = snapshot.Correlativo;
    }

    public Task AddAsync(Comprobante comprobante, CancellationToken cancellationToken = default)
    {
        _byId[comprobante.Id] = comprobante;
        _byVenta[comprobante.VentaId] = comprobante;
        return Task.CompletedTask;
    }

    public Task<Comprobante?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_byId.GetValueOrDefault(id));

    public Task<Comprobante?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_byVenta.GetValueOrDefault(ventaId));

    public Task<int> GetNextCorrelativoAsync(string serie, CancellationToken cancellationToken = default) =>
        Task.FromResult(Interlocked.Increment(ref _correlativo));

    public Task<IReadOnlyList<Comprobante>> ListPendingSunatRetryAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Comprobante>>(_byId.Values
            .Where(c => c.TieneReintentoAutomaticoPendiente)
            .OrderBy(c => c.NextSunatRetryAtUtc)
            .ToList());

    public Task<IReadOnlyList<Comprobante>> ListPendingPdfAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Comprobante>>(_byId.Values
            .Where(c => string.IsNullOrEmpty(c.PdfUrl) && c.EstadoSunat == EstadoSunat.Aceptado)
            .ToList());

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}

public sealed class InMemoryCajaTurnoRepository : ICajaTurnoRepository
{
    private readonly CajaTurno _turno;

    public InMemoryCajaTurnoRepository(Guid cajeroId)
    {
        _turno = CajaTurno.Abrir(cajeroId, 100m);
    }

    public Task<CajaTurno?> GetOpenByCajeroAsync(Guid cajeroId, CancellationToken cancellationToken = default) =>
        Task.FromResult<CajaTurno?>(_turno.CajeroId == cajeroId ? _turno : null);

    public Task<CajaTurno?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<CajaTurno?>(_turno.Id == id ? _turno : null);

    public Task AddAsync(CajaTurno caja, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
