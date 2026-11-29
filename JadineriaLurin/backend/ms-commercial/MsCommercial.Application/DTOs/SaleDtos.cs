using System.ComponentModel.DataAnnotations;

namespace MsCommercial.Application.DTOs;

public sealed class ClientePosDto
{
    public Guid? ClienteId { get; set; }

    [MaxLength(20)]
    public string? TipoDoc { get; set; } = "SinDocumento";

    [MaxLength(20)]
    public string? NumeroDoc { get; set; }

    [MaxLength(200)]
    public string? Nombre { get; set; }
}

public sealed class DatosEnvioDto
{
    [MaxLength(30)]
    public string? ClienteTelefono { get; set; }

    [MaxLength(300)]
    public string? DireccionEntrega { get; set; }

    [MaxLength(120)]
    public string? Distrito { get; set; }

    [MaxLength(300)]
    public string? ReferenciaUbicacion { get; set; }

    [MaxLength(500)]
    public string? NotasEspeciales { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal PesoTotalKg { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal VolumenTotalM3 { get; set; }
}

public sealed class ItemVentaPosDto
{
    [Required]
    public Guid ProductoId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Sku { get; set; } = null!;

    [Required]
    [MaxLength(200)]
    public string ProductoNombre { get; set; } = null!;

    [Required]
    [MaxLength(20)]
    public string TipoItem { get; set; } = "Insumo";

    [Range(1, int.MaxValue)]
    public int Cantidad { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal PrecioUnitario { get; set; }
}

public sealed class CreateVentaPosDto
{
    [Required]
    [MaxLength(20)]
    public string TipoVenta { get; set; } = "Minorista";

    [Required]
    [MaxLength(20)]
    public string TipoComprobante { get; set; } = "Boleta";

    public ClientePosDto? Cliente { get; set; }

    [Required]
    [MaxLength(30)]
    public string MedioPago { get; set; } = "Efectivo";

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal MontoRecibido { get; set; }

    public bool RequiereEnvio { get; set; }

    public DatosEnvioDto? DatosEnvio { get; set; }

    [Required]
    [MinLength(1)]
    public List<ItemVentaPosDto> Items { get; set; } = new();

    /// <summary>
    /// xmin::text del lote/insumo leído por el POS. Opcional: el inventario
    /// vuelve a validarlo con UPDATE ... WHERE xmin::text = @token antes de
    /// descontar, de modo que una venta concurrent con stock modificado falla
    /// en vez de sobrevender.
    /// </summary>
    public string? ConcurrencyToken { get; set; }
}

public sealed record DetalleVentaDto(
    Guid Id,
    Guid ProductoId,
    string Sku,
    string ProductoNombre,
    string TipoItem,
    int Cantidad,
    decimal PrecioUnitario,
    decimal DescuentoItem,
    decimal SubtotalItem);

public sealed record ComprobanteDto(
    Guid Id,
    Guid VentaId,
    string Serie,
    int NumeroCorrelativo,
    string NumeroCompleto,
    string Tipo,
    string EstadoSunat,
    string XmlDigestValue,
    string? CdrResponse,
    string QrData,
    string PdfUrl,
    DateTime FechaEmision);

public sealed record VentaSummaryDto(
    Guid Id,
    string CodigoVenta,
    DateTime FechaVenta,
    string ClienteNombre,
    string ClienteTipoDoc,
    string? ClienteNumeroDoc,
    string TipoVenta,
    string MedioPago,
    decimal Subtotal,
    decimal DescuentoTotal,
    decimal Igv,
    decimal Total,
    bool RequiereEnvio,
    string? TipoComprobante,
    string? Serie,
    int? NumeroCorrelativo,
    string? NumeroComprobante,
    string? EstadoSunat);

public sealed record VentaDetailDto(
    Guid Id,
    string CodigoVenta,
    Guid CajaTurnoId,
    DateTime FechaVenta,
    Guid? ClienteId,
    string ClienteNombre,
    string ClienteTipoDoc,
    string? ClienteNumeroDoc,
    Guid CajeroId,
    string TipoVenta,
    decimal Subtotal,
    decimal DescuentoTotal,
    decimal Igv,
    decimal Total,
    string MedioPago,
    decimal MontoRecibido,
    decimal Vuelto,
    bool RequiereEnvio,
    IReadOnlyList<DetalleVentaDto> Items,
    ComprobanteDto? Comprobante,
    Guid? DeliveryOrderId,
    string? DeliveryError,
    string EstadoVenta = "Confirmada",
    int DeliveryRetryAttempts = 0,
    string? ConcurrencyToken = null);

/// <summary>Venta con entrega logística pendiente de reintento.</summary>
public sealed record PendingDeliveryDto(
    Guid VentaId,
    string CodigoVenta,
    string EstadoVenta,
    string? DeliveryError,
    int Attempts,
    DateTime NextAttemptAtUtc);

public sealed class VentaQuery
{
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public string? TipoComprobante { get; set; }
    public string? EstadoSunat { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record ComprobanteFileDto(byte[] Content, string FileName, string ContentType);
