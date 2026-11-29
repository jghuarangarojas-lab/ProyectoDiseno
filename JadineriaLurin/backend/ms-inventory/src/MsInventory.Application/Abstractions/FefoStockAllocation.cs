namespace MsInventory.Application.Abstractions;

public sealed record StockLotAllocation(Guid LoteId, int Cantidad);

public sealed record FefoAllocationPlan(
    IReadOnlyList<StockLotAllocation> Allocations,
    int Shortage);

/// <summary>
/// Planificador puro de FEFO: el lote con menor fecha de vencimiento se consume
/// primero. El store aplica cada asignación con UPDATE condicional, por lo que
/// el plan sólo decide cuánto se intenta descontar de cada lote.
/// </summary>
public static class FefoStockAllocation
{
    public static FefoAllocationPlan Build(IEnumerable<StockDeductionLot> lots, int quantity)
    {
        if (quantity <= 0)
            return new FefoAllocationPlan(Array.Empty<StockLotAllocation>(), 0);

        var allocations = new List<StockLotAllocation>();
        var restante = quantity;

        foreach (var lote in lots
                     .Where(l => l.CantidadActual > 0)
                     .OrderBy(l => l.FechaVencimiento)
                     .ThenBy(l => l.Id))
        {
            if (restante == 0)
                break;

            var aDescontar = Math.Min(restante, lote.CantidadActual);
            allocations.Add(new StockLotAllocation(lote.Id, aDescontar));
            restante -= aDescontar;
        }

        return new FefoAllocationPlan(allocations, restante);
    }
}
