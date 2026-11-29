using System.ComponentModel.DataAnnotations;

namespace MsInventory.Application.DTOs;

// ---------------------------------------------------------------------------
// Catálogo unificado y categorías
// ---------------------------------------------------------------------------

public sealed record CatalogItemDto(
    Guid Id,
    string Sku,
    string Nombre,
    string? NombreCientifico,
    string Categoria,
    string Tipo,
    string? TipoDetalle,
    decimal PrecioUnitario,
    decimal StockDisponible,
    string UnidadMedida,
    string? ImagenUrl,
    int LotesDisponibles,
    Guid? EspecieId,
    Guid? InsumoId);

public sealed record CategoriaDto(
    Guid Id,
    string Nombre,
    string? Descripcion,
    string TipoCatalogo,
    bool Activo);

public sealed class CreateCategoriaDto
{
    [Required, MaxLength(120)]
    public string Nombre { get; set; } = null!;

    [MaxLength(300)]
    public string? Descripcion { get; set; }

    [Required]
    public string TipoCatalogo { get; set; } = null!;
}

public sealed record EspecieVegetalDto(
    Guid Id,
    Guid CategoriaId,
    string Sku,
    string NombreComun,
    string NombreCientifico,
    string TipoPlanta,
    int TiempoMaduracionDias,
    decimal PrecioUnitario,
    string? ImagenUrl,
    bool Activo,
    int StockDisponible);

public sealed class CreateEspecieVegetalDto
{
    [Required]
    public Guid CategoriaId { get; set; }

    [Required, MaxLength(50)]
    public string Sku { get; set; } = null!;

    [Required, MaxLength(200)]
    public string NombreComun { get; set; } = null!;

    [Required, MaxLength(200)]
    public string NombreCientifico { get; set; } = null!;

    [Required]
    public string TipoPlanta { get; set; } = null!;

    [Range(0, 3650)]
    public int TiempoMaduracionDias { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal PrecioUnitario { get; set; }

    [MaxLength(500)]
    public string? ImagenUrl { get; set; }
}

// ---------------------------------------------------------------------------
// Lotes de cultivo
// ---------------------------------------------------------------------------

public sealed record LoteCultivoDto(
    Guid Id,
    string CodigoLote,
    Guid EspecieId,
    string EspecieNombre,
    string EspecieSku,
    int CantidadInicial,
    int CantidadActual,
    DateOnly FechaSiembra,
    DateOnly FechaVencimiento,
    string Estado,
    string Sector,
    string NaveInvernadero,
    string MesaBancal,
    int DiasRestantes,
    string NivelAlerta);

public sealed class CreateLoteCultivoDto
{
    [Required, MaxLength(80)]
    public string CodigoLote { get; set; } = null!;

    [Required]
    public Guid EspecieId { get; set; }

    [Range(1, int.MaxValue)]
    public int CantidadInicial { get; set; }

    public DateOnly FechaSiembra { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    [Required]
    public string Estado { get; set; } = null!;

    [Required, MaxLength(80)]
    public string Sector { get; set; } = null!;

    [Required, MaxLength(80)]
    public string NaveInvernadero { get; set; } = null!;

    [Required, MaxLength(80)]
    public string MesaBancal { get; set; } = null!;
}

public sealed class UpdateLoteDto
{
    public string? Estado { get; set; }
    public string? Sector { get; set; }
    public string? NaveInvernadero { get; set; }
    public string? MesaBancal { get; set; }
}

// ---------------------------------------------------------------------------
// Mermas con evidencia
// ---------------------------------------------------------------------------

public sealed record RegistroMermaDto(
    Guid Id,
    Guid LoteId,
    string CodigoLote,
    int CantidadAfectada,
    string Causa,
    DateTime FechaRegistro,
    string EvidenciaFotograficaUrl,
    string? Observaciones,
    Guid RegistradoPorUserId);

public sealed class CreateRegistroMermaDto
{
    public Guid LoteId { get; set; }
    public int CantidadAfectada { get; set; }
    public string Causa { get; set; } = null!;
    public string? Observaciones { get; set; }
}

public sealed class CreateRegistroMermaCommand
{
    public Guid LoteId { get; set; }
    public int CantidadAfectada { get; set; }
    public string Causa { get; set; } = null!;
    public string? Observaciones { get; set; }
    public Stream EvidenciaFotoStream { get; set; } = null!;
    public string EvidenciaFotoFileName { get; set; } = null!;
    public Guid RegistradoPorUserId { get; set; }
}

// ---------------------------------------------------------------------------
// Productos e insumos
// ---------------------------------------------------------------------------

public sealed record ProductoInsumoDto(
    Guid Id,
    Guid CategoriaId,
    string Sku,
    string Nombre,
    string TipoInsumo,
    decimal StockActual,
    decimal StockMinimo,
    decimal PrecioUnitario,
    string UnidadMedida,
    DateOnly? FechaVencimiento,
    string? ImagenUrl,
    bool Activo,
    bool BajoStock,
    int DiasParaVencimiento);

public sealed class CreateProductoInsumoDto
{
    [Required]
    public Guid CategoriaId { get; set; }

    [Required, MaxLength(50)]
    public string Sku { get; set; } = null!;

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = null!;

    [Required]
    public string TipoInsumo { get; set; } = null!;

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal StockActual { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal StockMinimo { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal PrecioUnitario { get; set; }

    [Required, MaxLength(30)]
    public string UnidadMedida { get; set; } = null!;

    public DateOnly? FechaVencimiento { get; set; }

    [MaxLength(500)]
    public string? ImagenUrl { get; set; }
}

public sealed class RestockInsumoDto
{
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal CantidadIngreso { get; set; }

    public DateOnly? NuevaFechaVencimiento { get; set; }
}

// ---------------------------------------------------------------------------
// Integración síncrona con ventas POS (FEFO) y alertas
// ---------------------------------------------------------------------------

public sealed class StockBatchItemDto
{
    [Required]
    public Guid ProductoId { get; set; }

    [Required]
    public string TipoItem { get; set; } = null!;

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal Cantidad { get; set; }

    /// <summary>
    /// Lote exacto devuelto por el descuento FEFO. En la compensación permite
    /// reintegrar aunque el lote haya quedado en estado Agotado.
    /// </summary>
    public string? CodigoLote { get; set; }
}

public sealed class DeductStockBatchDto
{
    [Required]
    public Guid VentaId { get; set; }

    [Required, MinLength(1, ErrorMessage = "La venta debe incluir al menos un item.")]
    public List<StockBatchItemDto> Items { get; set; } = new();

    /// <summary>
    /// Token optimista opcional (xmin::text). Valores que no sean numéricos,
    /// como la clave de idempotencia del POS, se ignoran.
    /// </summary>
    public string? ConcurrencyToken { get; set; }
}

public sealed class ReleaseStockBatchDto
{
    [Required]
    public Guid VentaId { get; set; }

    [Required, MinLength(1, ErrorMessage = "La anulación debe incluir al menos un item.")]
    public List<StockBatchItemDto> Items { get; set; } = new();
}

public sealed record StockBatchItemResultDto(
    Guid ProductoId,
    string TipoItem,
    decimal Cantidad,
    string Estado,
    string? CodigoLote,
    decimal StockRestante,
    string? ConcurrencyToken = null);

public sealed record StockBatchResultDto(
    Guid VentaId,
    IReadOnlyList<StockBatchItemResultDto> Items,
    IReadOnlyList<LowStockAlertDto> Alertas);

public sealed record LowStockAlertDto(
    Guid ProductoId,
    string Sku,
    string Nombre,
    string Categoria,
    decimal StockActual,
    decimal StockMinimo,
    decimal CantidadSugerida);

public sealed record InventoryDashboardDto(
    int PlantasDisponibles,
    int LotesPorVencer,
    int LotesVencidos,
    decimal MermasDelMes,
    int AlertasStock);

/// <summary>Compatibilidad con el contrato anterior de ms-commercial.</summary>
public sealed class LegacyDeductStockRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
    public string? ConcurrencyToken { get; set; }
}

public sealed class LegacyDeductStockResponse
{
    public Guid ProductId { get; set; }
    public string Sku { get; set; } = null!;
    public string CommonName { get; set; } = null!;
    public decimal StockAvailable { get; set; }
    public decimal StockMinimum { get; set; }
    public bool AlertTriggered { get; set; }
    public string? ConcurrencyToken { get; set; }
}
