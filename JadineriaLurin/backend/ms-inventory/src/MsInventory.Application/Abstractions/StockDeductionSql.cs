namespace MsInventory.Application.Abstractions;

/// <summary>
/// SQL canónico usado por la ruta legacy de descuento. Se mantiene aquí para
/// poder verificarlo con tests unitarios sin exigir una base de datos local.
/// Las columnas y tablas existen en las migraciones actuales; no se requiere
/// ningún cambio de esquema (xmin es la versión interna de PostgreSQL).
/// </summary>
public static class StockDeductionSql
{
    public static string BuildProductUpdateSql(bool withConcurrencyToken) =>
        """
        UPDATE inventory.product_plants
           SET stock_available = stock_available - @quantity,
               updated_at = now()
         WHERE id = @productId
           AND stock_available >= @quantity
        """ + (withConcurrencyToken
            ? "\n       AND xmin::text = @token"
            : string.Empty) + """

        RETURNING stock_available, xmin::text AS concurrency_token
        """;

    /// <summary>
    /// Bloqueo pesimista de los lotes candidatos. Dos cajeros que vendan la
    /// última unidad se serializan aquí: el segundo ve la cantidad ya
    /// descontada cuando obtiene el lock.
    /// </summary>
    public const string LotLockSql =
        """
        SELECT id, cantidad_actual, fecha_vencimiento, estado, codigo_lote
          FROM inventory.lotes_cultivo
         WHERE especie_id = @especieId
           AND estado = @disponible
           AND fecha_vencimiento >= CURRENT_DATE
           AND cantidad_actual > 0
         ORDER BY fecha_vencimiento, id
           FOR UPDATE
        """;

    public static string BuildLotUpdateSql(bool withConcurrencyToken) =>
        """
        UPDATE inventory.lotes_cultivo
           SET cantidad_actual = cantidad_actual - @quantity,
               estado = CASE WHEN cantidad_actual - @quantity = 0 THEN @agotado ELSE estado END
         WHERE id = @loteId
           AND cantidad_actual >= @quantity
           AND estado = @disponible
           AND fecha_vencimiento >= CURRENT_DATE
        """ + (withConcurrencyToken
            ? "\n       AND xmin::text = @token"
            : string.Empty) + """

        RETURNING cantidad_actual AS stock_available, xmin::text AS concurrency_token
        """;

    public static readonly string LotUpdateSql = BuildLotUpdateSql(false);

    /// <summary>Descuento condicional de insumos en la ruta batch del POS.</summary>
    public static string BuildInsumoUpdateSql(bool withConcurrencyToken) =>
        """
        UPDATE inventory.productos_insumo
           SET stock_actual = stock_actual - @quantity
         WHERE id = @productoId
           AND stock_actual >= @quantity
        """ + (withConcurrencyToken
            ? "\n       AND xmin::text = @token"
            : string.Empty) + """

        RETURNING stock_actual, sku, nombre, stock_minimo, tipo_insumo,
                  xmin::text AS concurrency_token
        """;
}
