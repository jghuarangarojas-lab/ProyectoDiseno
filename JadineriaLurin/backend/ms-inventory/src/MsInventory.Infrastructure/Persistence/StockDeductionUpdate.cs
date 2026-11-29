namespace MsInventory.Infrastructure.Persistence;

/// <summary>
/// Tipo sin clave usado sólo para materializar el RETURNING de los UPDATE
/// atómicos. ToView(null) evita crear cualquier objeto en la base de datos.
/// </summary>
public sealed class StockDeductionUpdate
{
    public decimal StockAvailable { get; set; }
    public string ConcurrencyToken { get; set; } = string.Empty;
}
