using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using MsInventory.Application.Abstractions;
using MsInventory.Application.DTOs;
using MsInventory.Application.Services;
using MsInventory.Domain.Abstractions;
using MsInventory.Domain.Exceptions;
using Xunit;

namespace MsInventory.Tests;

public class StockDeductionTests
{
    [Fact]
    public async Task TwoConcurrentDeductions_OnLastUnit_OnlyOneSucceeds()
    {
        var store = new AtomicFakeStockDeductionStore(available: 1);
        var service = CreateService(store);
        var productId = Guid.NewGuid();

        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            start.Wait();
            try
            {
                await service.DeductStockForSaleAsync(
                    new DeductStockRequest(productId, 1, "POS"),
                    CancellationToken.None);
                return true;
            }
            catch (InsufficientStockException)
            {
                return false;
            }
        })).ToArray();

        start.Set();
        var results = await Task.WhenAll(tasks);

        Assert.Single(results.Where(success => success));
        Assert.Single(results.Where(success => !success));
        Assert.Equal(0, store.Remaining);
    }

    [Fact]
    public async Task DeductStockForSaleAsync_ForwardsAndExposesConcurrencyToken()
    {
        var store = new RecordingStockDeductionStore("xmin-42");
        var service = CreateService(store);
        var productId = Guid.NewGuid();

        var result = await service.DeductStockForSaleAsync(
            new DeductStockRequest(productId, 2, "POS", "xmin-41"));

        Assert.Equal("xmin-41", store.LastCommand?.ConcurrencyToken);
        Assert.Equal("xmin-42", result.ConcurrencyToken);
        Assert.Equal(2, result.StockAvailable);
    }

    [Fact]
    public void Fefo_ChoosesLotWithEarliestExpirationFirst()
    {
        var masTarde = Guid.NewGuid();
        var masPronto = Guid.NewGuid();
        var lotes = new[]
        {
            new StockDeductionLot(masTarde, 5, new DateOnly(2026, 12, 31), "DisponibleVenta"),
            new StockDeductionLot(masPronto, 2, new DateOnly(2026, 11, 30), "DisponibleVenta")
        };

        var plan = FefoStockAllocation.Build(lotes, 4);

        Assert.Equal(masPronto, plan.Allocations[0].LoteId);
        Assert.Equal(2, plan.Allocations[0].Cantidad);
        Assert.Equal(masTarde, plan.Allocations[1].LoteId);
        Assert.Equal(2, plan.Allocations[1].Cantidad);
        Assert.Equal(0, plan.Shortage);
    }

    [Fact]
    public void ProductUpdateSql_UsesConditionalWhereAndXminToken()
    {
        var conToken = StockDeductionSql.BuildProductUpdateSql(withConcurrencyToken: true);
        var sinToken = StockDeductionSql.BuildProductUpdateSql(withConcurrencyToken: false);

        Assert.Contains("UPDATE inventory.product_plants", conToken);
        Assert.Contains("stock_available = stock_available - @quantity", conToken);
        Assert.Contains("stock_available >= @quantity", conToken);
        Assert.Contains("AND xmin::text = @token", conToken);
        Assert.Contains("RETURNING stock_available, xmin::text AS concurrency_token", conToken);

        Assert.Contains("stock_available >= @quantity", sinToken);
        Assert.DoesNotContain("@token", sinToken);
        Assert.Contains("RETURNING stock_available, xmin::text AS concurrency_token", sinToken);
    }

    [Fact]
    public void LotUpdateSql_IsConditionalAndFefoCompatible()
    {
        Assert.Contains("UPDATE inventory.lotes_cultivo", StockDeductionSql.LotUpdateSql);
        Assert.Contains("cantidad_actual = cantidad_actual - @quantity", StockDeductionSql.LotUpdateSql);
        Assert.Contains("cantidad_actual >= @quantity", StockDeductionSql.LotUpdateSql);
        Assert.Contains("estado = @disponible", StockDeductionSql.LotUpdateSql);
        Assert.Contains("fecha_vencimiento >= CURRENT_DATE", StockDeductionSql.LotUpdateSql);
        Assert.Contains("xmin::text AS concurrency_token", StockDeductionSql.LotUpdateSql);
    }

    [Fact]
    public void PosBatchSql_UsesPessimisticLockAndOptionalToken()
    {
        Assert.Contains("FOR UPDATE", StockDeductionSql.LotLockSql);
        Assert.Contains("ORDER BY fecha_vencimiento, id", StockDeductionSql.LotLockSql);

        var conToken = StockDeductionSql.BuildLotUpdateSql(true);
        var sinToken = StockDeductionSql.BuildLotUpdateSql(false);

        Assert.Contains("AND xmin::text = @token", conToken);
        Assert.DoesNotContain("@token", sinToken);
        Assert.Contains("RETURNING cantidad_actual", conToken);

        Assert.Contains("UPDATE inventory.productos_insumo", StockDeductionSql.BuildInsumoUpdateSql(true));
        Assert.Contains("stock_actual >= @quantity", StockDeductionSql.BuildInsumoUpdateSql(false));
        Assert.Contains("AND xmin::text = @token", StockDeductionSql.BuildInsumoUpdateSql(true));
        Assert.DoesNotContain("@token", StockDeductionSql.BuildInsumoUpdateSql(false));
    }

    [Fact]
    public async Task PosBatchDeduct_DelegatesToAtomicStore_AndExposesConcurrencyToken()
    {
        var store = new RecordingStockDeductionStore("xmin-99");
        var service = new InventoryManagementService(
            Mock.Of<IInventoryCatalogRepository>(),
            Mock.Of<IFileStorageService>(),
            Mock.Of<IInventoryAlertNotifier>(),
            Mock.Of<IInventoryUnitOfWork>(),
            store);
        var productoId = Guid.NewGuid();

        var resultado = await service.DeductStockBatchAsync(new DeductStockBatchDto
        {
            VentaId = Guid.NewGuid(),
            ConcurrencyToken = "xmin-98",
            Items = new List<StockBatchItemDto>
            {
                new() { ProductoId = productoId, TipoItem = "Especie", Cantidad = 1 }
            }
        });

        Assert.NotNull(store.LastBatchCommand);
        Assert.Equal("xmin-98", store.LastBatchCommand!.ConcurrencyToken);
        Assert.Single(store.LastBatchCommand.Items);
        Assert.Equal("xmin-99", resultado.Items[0].ConcurrencyToken);
    }

    private static InventoryService CreateService(IStockDeductionStore store) =>
        new(
            Mock.Of<IInventoryRepository>(),
            Mock.Of<IFileStorageService>(),
            Mock.Of<ILowStockNotifier>(),
            store);

    /// <summary>CAS determinista: reproduces the UPDATE ... WHERE stock &gt;= qty condition.</summary>
    private sealed class AtomicFakeStockDeductionStore : IStockDeductionStore
    {
        private readonly object _gate = new();
        private int _remaining;

        public AtomicFakeStockDeductionStore(int available) => _remaining = available;

        public int Remaining
        {
            get { lock (_gate) return _remaining; }
        }

        public Task<StockDeductionResult> DeductAsync(
            StockDeductionCommand command,
            CancellationToken cancellationToken = default)
        {
            lock (_gate)
            {
                if (_remaining < command.Quantity)
                    throw new InsufficientStockException("P1", "Producto de prueba", command.Quantity, _remaining);

                _remaining -= (int)command.Quantity;
                return Task.FromResult(new StockDeductionResult(
                    command.ProductId,
                    "P1",
                    "Producto de prueba",
                    "Plantas",
                    _remaining,
                    0,
                    $"xmin-{_remaining}"));
            }
        }

        public Task<StockBatchDeductionResult> DeductBatchAsync(
            StockBatchDeductionCommand command,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new StockBatchDeductionResult(
                Array.Empty<StockBatchDeductionLine>(),
                Array.Empty<MsInventory.Domain.Events.LowStockDetectedEvent>()));
    }

    private sealed class RecordingStockDeductionStore : IStockDeductionStore
    {
        private readonly string _token;

        public RecordingStockDeductionStore(string token) => _token = token;

        public StockDeductionCommand? LastCommand { get; private set; }
        public StockBatchDeductionCommand? LastBatchCommand { get; private set; }

        public Task<StockDeductionResult> DeductAsync(
            StockDeductionCommand command,
            CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            return Task.FromResult(new StockDeductionResult(
                command.ProductId,
                "P1",
                "Producto de prueba",
                "Plantas",
                2,
                10,
                _token));
        }

        public Task<StockBatchDeductionResult> DeductBatchAsync(
            StockBatchDeductionCommand command,
            CancellationToken cancellationToken = default)
        {
            LastBatchCommand = command;
            return Task.FromResult(new StockBatchDeductionResult(
                new[]
                {
                    new StockBatchDeductionLine(
                        command.Items[0].ProductoId,
                        "Especie",
                        command.Items[0].Cantidad,
                        "DisponibleVenta",
                        "L-1",
                        1,
                        _token)
                },
                Array.Empty<MsInventory.Domain.Events.LowStockDetectedEvent>()));
        }
    }
}
