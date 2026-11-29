using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Application.Exceptions;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Tests.Fakes;

public sealed class FakeInventoryClient : IInventoryClient
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, decimal> _stock;

    public FakeInventoryClient(params (Guid Id, string Sku, decimal Stock)[] productos)
    {
        Productos = productos
            .Select(p => new InventoryProduct(p.Id, p.Sku, p.Sku, "Plantas", p.Stock, null))
            .ToList();
        _stock = productos.ToDictionary(p => p.Id, p => p.Stock);
    }

    public IReadOnlyList<InventoryProduct> Productos { get; }
    public int LegacyDeductCount { get; private set; }
    public int BatchDeductCount { get; private set; }
    public int ReleaseCount { get; private set; }
    public string? UltimoToken { get; private set; }
    public string? UltimoLoteCompensado { get; private set; }
    public decimal Stock(Guid productoId) => _stock[productoId];

    public Task<IReadOnlyList<InventoryProduct>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Productos);

    public Task DeductStockAsync(Guid productoId, int cantidad, string motivo, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            Descontar(productoId, cantidad);
            LegacyDeductCount++;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<InventoryStockLineResult>> DeductStockBatchAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockItem> items,
        string? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<InventoryStockLineResult> lineas;
        lock (_sync)
        {
            UltimoToken = concurrencyToken;
            lineas = items.Select(item => new InventoryStockLineResult(
                item.ProductoId,
                item.TipoItem,
                item.Cantidad,
                $"LOTE-{item.ProductoId:N}",
                concurrencyToken ?? "42")).ToList();

            foreach (var item in items)
                Descontar(item.ProductoId, item.Cantidad);

            BatchDeductCount++;
        }
        return Task.FromResult(lineas);
    }

    public Task ReleaseStockAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockItem> items,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            foreach (var item in items)
            {
                _stock[item.ProductoId] += item.Cantidad;
                if (item.CodigoLote is not null)
                    UltimoLoteCompensado = item.CodigoLote;
            }

            ReleaseCount++;
        }
        return Task.CompletedTask;
    }

    private void Descontar(Guid productoId, decimal cantidad)
    {
        if (!_stock.TryGetValue(productoId, out var disponible) || disponible < cantidad)
            throw new IntegrationException($"Stock insuficiente para {productoId}.");

        _stock[productoId] = disponible - cantidad;
    }
}

public sealed class FakeDeliveryClient : IDeliveryClient
{
    public bool Falla { get; set; }
    public bool LanzaTimeout { get; set; }
    public int Llamadas { get; private set; }
    public Guid? UltimoOrderId { get; set; } = Guid.NewGuid();

    public Task<Guid?> CreateFromSaleAsync(DeliveryFromSaleRequest request, CancellationToken cancellationToken = default)
    {
        Llamadas++;
        if (Falla)
            throw new IntegrationException("ms-delivery caído (simulado).");

        if (LanzaTimeout)
            throw new TaskCanceledException("ms-delivery timeout (simulado).");

        return Task.FromResult(UltimoOrderId);
    }
}

public sealed class FakeSunatBillingService : ISunatBillingService
{
    public bool LanzaExcepcion { get; set; }
    public EstadoSunat Estado { get; set; } = EstadoSunat.Aceptado;
    public bool TimedOut { get; set; }
    public int Llamadas { get; private set; }

    public Task<SunatSendResult> SendAsync(
        Comprobante comprobante,
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        Llamadas++;
        if (LanzaExcepcion)
            throw new TimeoutException("SUNAT no respondió (simulado).");

        return Task.FromResult(new SunatSendResult(
            Estado,
            Estado == EstadoSunat.Aceptado ? "<cdr><ResponseCode>0</ResponseCode></cdr>" : "SUNAT lento (simulado).",
            TimedOut));
    }
}

public sealed class FakeUblDocumentGenerator : IUblDocumentGenerator
{
    public UblDocument Generate(Venta venta, Comprobante comprobante) =>
        new("<Invoice />", "digest", "QR-VENTA");
}

public sealed class FakeReceiptPdfGenerator : IReceiptPdfGenerator
{
    public byte[] Generate(Venta venta, Comprobante comprobante) => new byte[] { 1, 2, 3 };
}

public sealed class FakeReceiptStorage : IReceiptStorage
{
    public Task<string> SaveAsync(Guid comprobanteId, byte[] content, CancellationToken cancellationToken = default) =>
        Task.FromResult($"/receipts/{comprobanteId}/pdf");

    public Task<byte[]?> ReadAsync(Guid comprobanteId, CancellationToken cancellationToken = default) =>
        Task.FromResult<byte[]?>(null);
}

public sealed class FakePriceProvider : IProductPriceProvider
{
    private readonly ProductPrice _precio;

    public FakePriceProvider(decimal minorista, decimal mayorista) =>
        _precio = new ProductPrice(minorista, mayorista);

    public ProductPrice Get(string sku, string categoria) => _precio;
}

public sealed class InMemoryPendingDeliveryOutbox : IPendingDeliveryOutbox
{
    private readonly Dictionary<Guid, PendingDeliveryRecord> _registros = new();

    public Task SaveAsync(PendingDeliveryRecord record, CancellationToken cancellationToken = default)
    {
        _registros[record.VentaId] = record;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<PendingDeliveryRecord>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PendingDeliveryRecord>>(_registros.Values.ToList());

    public Task<PendingDeliveryRecord?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_registros.GetValueOrDefault(ventaId));

    public Task<PendingDeliveryRecord?> GetByIdempotencyKeyAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_registros.Values.FirstOrDefault(r =>
            string.Equals(r.IdempotencyKey, key, StringComparison.Ordinal)));

    public Task RemoveAsync(Guid ventaId, CancellationToken cancellationToken = default)
    {
        _registros.Remove(ventaId);
        return Task.CompletedTask;
    }
}
