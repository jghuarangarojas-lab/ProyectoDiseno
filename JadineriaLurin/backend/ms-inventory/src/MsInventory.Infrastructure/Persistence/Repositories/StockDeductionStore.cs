using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MsInventory.Application.Abstractions;
using MsInventory.Domain.Enums;
using MsInventory.Domain.Events;
using MsInventory.Domain.Exceptions;
using Npgsql;

namespace MsInventory.Infrastructure.Persistence.Repositories;

/// <summary>
/// Descuento legacy atómico y FEFO sin tocar el esquema:
/// <list type="number">
/// <item>UPDATE condicional de product_plants (stock_available &gt;= qty y token xmin opcional).</item>
/// <item>Si el SKU del producto tiene especie y lotes, UPDATE condicional FEFO de lotes_cultivo.</item>
/// </list>
/// Ambos UPDATE ocurren en la misma transacción; cualquier fallo revierte el producto.
/// </summary>
public sealed class StockDeductionStore : IStockDeductionStore
{
    private sealed record ProductSnapshot(
        string Sku,
        string CommonName,
        string Category,
        decimal StockAvailable,
        decimal StockMinimum,
        Guid? EspecieId);

    private sealed record LockedLot(
        Guid Id,
        int CantidadActual,
        DateOnly FechaVencimiento,
        string Estado,
        string CodigoLote);

    private readonly InventoryDbContext _db;
    private readonly IInventoryUnitOfWork _unitOfWork;

    public StockDeductionStore(InventoryDbContext db, IInventoryUnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
    }

    public async Task<StockDeductionResult> DeductAsync(
        StockDeductionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.Quantity <= 0)
            throw new DomainException("La cantidad a descontar debe ser mayor a cero.");

        var withToken = !string.IsNullOrWhiteSpace(command.ConcurrencyToken);

        await _unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var product = await (
                    from p in _db.ProductPlants.AsNoTracking()
                    join e in _db.Especies.AsNoTracking() on p.Sku equals e.Sku into especies
                    from e in especies.DefaultIfEmpty()
                    where p.Id == command.ProductId
                    select new ProductSnapshot(
                        p.Sku,
                        p.CommonName,
                        p.Category,
                        p.StockAvailable,
                        p.StockMinimum,
                        e == null ? (Guid?)null : e.Id))
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ProductNotFoundException(command.ProductId);

            var lotes = product.EspecieId.HasValue
                ? await _db.Lotes
                    .AsNoTracking()
                    .Where(l =>
                        l.EspecieId == product.EspecieId.Value &&
                        l.Estado == EstadoLote.DisponibleVenta &&
                        l.FechaVencimiento >= DateOnly.FromDateTime(DateTime.UtcNow) &&
                        l.CantidadActual > 0)
                    .OrderBy(l => l.FechaVencimiento)
                    .ThenBy(l => l.Id)
                    .Select(l => new StockDeductionLot(
                        l.Id,
                        l.CantidadActual,
                        l.FechaVencimiento,
                        EstadoLote.DisponibleVenta.ToString()))
                    .ToListAsync(cancellationToken)
                : new List<StockDeductionLot>();

            var tieneLotes = lotes.Count > 0;
            int cantidadEntera = 0;
            FefoAllocationPlan plan = new(Array.Empty<StockLotAllocation>(), 0);

            if (tieneLotes)
            {
                if (command.Quantity != decimal.Truncate(command.Quantity) || command.Quantity > int.MaxValue)
                    throw new DomainException(
                        "Las ventas de plantas con lotes requieren una cantidad entera de unidades.");

                cantidadEntera = (int)command.Quantity;
                plan = FefoStockAllocation.Build(lotes, cantidadEntera);

                if (plan.Shortage > 0)
                    throw new InsufficientStockException(
                        product.Sku,
                        product.CommonName,
                        command.Quantity,
                        product.StockAvailable);
            }

            var productParameters = new List<object>
            {
                new NpgsqlParameter("productId", command.ProductId),
                new NpgsqlParameter("quantity", command.Quantity)
            };
            if (withToken)
                productParameters.Add(new NpgsqlParameter("token", command.ConcurrencyToken!));

            var updatedProduct = await _db.StockDeductionUpdates
                .FromSqlRaw(
                    StockDeductionSql.BuildProductUpdateSql(withToken),
                    productParameters.ToArray())
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (updatedProduct.Count == 0)
            {
                throw new InsufficientStockException(
                    product.Sku,
                    product.CommonName,
                    command.Quantity,
                    product.StockAvailable);
            }

            foreach (var allocation in plan.Allocations)
            {
                var lotParameters = new object[]
                {
                    new NpgsqlParameter("loteId", allocation.LoteId),
                    new NpgsqlParameter("quantity", allocation.Cantidad),
                    new NpgsqlParameter("agotado", EstadoLote.Agotado.ToString()),
                    new NpgsqlParameter("disponible", EstadoLote.DisponibleVenta.ToString())
                };

                var updatedLot = await _db.StockDeductionUpdates
                    .FromSqlRaw(StockDeductionSql.LotUpdateSql, lotParameters)
                    .AsNoTracking()
                    .ToListAsync(cancellationToken);

                if (updatedLot.Count == 0)
                {
                    throw new InsufficientStockException(
                        product.Sku,
                        product.CommonName,
                        command.Quantity,
                        product.StockAvailable);
                }
            }

            await _unitOfWork.CommitAsync(cancellationToken);

            return new StockDeductionResult(
                command.ProductId,
                product.Sku,
                product.CommonName,
                product.Category,
                updatedProduct[0].StockAvailable,
                product.StockMinimum,
                updatedProduct[0].ConcurrencyToken);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<StockBatchDeductionResult> DeductBatchAsync(
        StockBatchDeductionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.Items is null || command.Items.Count == 0)
            throw new DomainException("La venta debe incluir al menos un item.");

        // La clave de idempotencia del POS no es un xmin; no se aplica como
        // token optimista para no rechazar ventas válidas por un valor ajeno.
        var token = EsTokenValido(command.ConcurrencyToken)
            ? command.ConcurrencyToken
            : null;

        await _unitOfWork.BeginAsync(cancellationToken);
        try
        {
            var connection = _db.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
                await connection.OpenAsync(cancellationToken);

            var transaction = _db.Database.CurrentTransaction?.GetDbTransaction()
                ?? throw new InvalidOperationException(
                    "No hay transacción activa para el descuento batch del POS.");

            var resultados = new List<StockBatchDeductionLine>();
            var alertas = new List<LowStockDetectedEvent>();

            async Task DeductEspecieAsync(StockBatchDeductionItem item)
            {
                if (item.Cantidad != decimal.Truncate(item.Cantidad) || item.Cantidad > int.MaxValue)
                    throw new DomainException(
                        "Las ventas de plantas con lotes requieren una cantidad entera de unidades.");

                var cantidad = (int)item.Cantidad;

                // El POS envía el id de product_plants, pero los lotes se bloquean
                // por especie_id. No hay FK: la correlación entre ambos modelos es
                // el SKU (igual que en la ruta legacy DeductAsync).
                var especieId = await (
                        from p in _db.ProductPlants.AsNoTracking()
                        join e in _db.Especies.AsNoTracking() on p.Sku equals e.Sku
                        where p.Id == item.ProductoId
                        select (Guid?)e.Id)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new ProductNotFoundException(item.ProductoId);

                // Bloqueo pesimista: serialize a los cajeros que compiten por el
                // mismo lote. El segundo ve la cantidad ya actualizada.
                using var lockCommand = BuildCommand(
                    connection,
                    transaction,
                    StockDeductionSql.LotLockSql,
                    ("especieId", especieId),
                    ("disponible", EstadoLote.DisponibleVenta.ToString()));

                var lotes = new List<LockedLot>();
                await using (var reader = await lockCommand.ExecuteReaderAsync(cancellationToken))
                {
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        lotes.Add(new LockedLot(
                            reader.GetGuid(0),
                            reader.GetInt32(1),
                            DateOnly.FromDateTime(reader.GetDateTime(2)),
                            reader.GetString(3),
                            reader.GetString(4)));
                    }
                }

                var plan = FefoStockAllocation.Build(
                    lotes.Select(lote => new StockDeductionLot(
                        lote.Id,
                        lote.CantidadActual,
                        lote.FechaVencimiento,
                        lote.Estado)),
                    cantidad);

                if (plan.Shortage > 0)
                    throw new DomainException(
                        $"Stock insuficiente para la especie '{item.ProductoId}': " +
                        $"faltan {plan.Shortage} unidades (criterio FEFO).");

                var porId = lotes.ToDictionary(lote => lote.Id);
                var esPrimeraAsignacion = true;

                foreach (var asignacion in plan.Allocations)
                {
                    var lote = porId[asignacion.LoteId];
                    var usaToken = esPrimeraAsignacion && token is not null;
                    esPrimeraAsignacion = false;

                    using var update = BuildCommand(
                        connection,
                        transaction,
                        StockDeductionSql.BuildLotUpdateSql(usaToken),
                        ("loteId", asignacion.LoteId),
                        ("quantity", asignacion.Cantidad),
                        ("agotado", EstadoLote.Agotado.ToString()),
                        ("disponible", EstadoLote.DisponibleVenta.ToString()));
                    if (usaToken)
                        AddToken(update, token!);

                    string concurrencyToken;
                    await using (var updated = await update.ExecuteReaderAsync(cancellationToken))
                    {
                        if (!await updated.ReadAsync(cancellationToken))
                            throw new DomainException(
                                $"El lote '{lote.CodigoLote}' cambió durante la venta. Reintente la operación.");

                        concurrencyToken = updated.GetString(1);
                    }

                    var restante = lote.CantidadActual - asignacion.Cantidad;
                    resultados.Add(new StockBatchDeductionLine(
                        item.ProductoId,
                        TipoItemStock.Especie.ToString(),
                        asignacion.Cantidad,
                        restante == 0 ? EstadoLote.Agotado.ToString() : lote.Estado,
                        lote.CodigoLote,
                        restante,
                        concurrencyToken));
                }
            }

            async Task DeductInsumoAsync(StockBatchDeductionItem item)
            {
                var usaToken = token is not null;
                using var update = BuildCommand(
                    connection,
                    transaction,
                    StockDeductionSql.BuildInsumoUpdateSql(usaToken),
                    ("productoId", item.ProductoId),
                    ("quantity", item.Cantidad));
                if (usaToken)
                    AddToken(update, token!);

                string sku;
                string nombre;
                string categoria;
                decimal restante;
                decimal minimo;
                string concurrencyToken;

                await using (var reader = await update.ExecuteReaderAsync(cancellationToken))
                {
                    if (!await reader.ReadAsync(cancellationToken))
                        throw new DomainException(
                            $"Stock insuficiente para el insumo '{item.ProductoId}' o fue modificado por otra operación.");

                    restante = reader.GetDecimal(0);
                    sku = reader.GetString(1);
                    nombre = reader.GetString(2);
                    minimo = reader.GetDecimal(3);
                    categoria = reader.GetString(4);
                    concurrencyToken = reader.GetString(5);
                }

                var critico = restante <= minimo;
                resultados.Add(new StockBatchDeductionLine(
                    item.ProductoId,
                    TipoItemStock.Insumo.ToString(),
                    item.Cantidad,
                    critico ? "StockCritico" : "StockNormal",
                    null,
                    restante,
                    concurrencyToken));

                if (critico)
                    alertas.Add(new LowStockDetectedEvent(
                        item.ProductoId, sku, nombre, categoria, restante, minimo));
            }

            foreach (var item in command.Items)
            {
                if (item.Cantidad <= 0)
                    throw new DomainException("La cantidad a descontar debe ser mayor a cero.");

                if (item.TipoItem == TipoItemStock.Especie)
                    await DeductEspecieAsync(item);
                else
                    await DeductInsumoAsync(item);
            }

            await _unitOfWork.CommitAsync(cancellationToken);
            return new StockBatchDeductionResult(resultados, alertas);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static bool EsTokenValido(string? token) =>
        !string.IsNullOrWhiteSpace(token) && long.TryParse(token, out _);

    private static DbCommand BuildCommand(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        return command;
    }

    private static void AddToken(DbCommand command, string token)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = "token";
        parameter.Value = token;
        command.Parameters.Add(parameter);
    }
}
