using System.ComponentModel.DataAnnotations;
using MsServices.Domain.Enums;

namespace MsServices.Application.DTOs;

public sealed class CreateProyectoDto
{
    public Guid ClienteId { get; set; }
    public Guid ServicioCatalogoId { get; set; }

    [Required, MaxLength(200)]
    public string NombreProyecto { get; set; } = null!;

    [Required, MaxLength(2000)]
    public string DescripcionRequerimiento { get; set; } = null!;

    [Required, MaxLength(300)]
    public string DireccionObra { get; set; } = null!;
}

public sealed class UpdateProposalDto
{
    [Range(0.01, 999999999)]
    public decimal PresupuestoTotal { get; set; }

    [Required, MaxLength(4000)]
    public string DescripcionTecnica { get; set; } = null!;

    [MaxLength(40)]
    public string? AvanzarEstado { get; set; } = nameof(EstadoProyectoEnum.PresupuestoEnviado);
}

public sealed class ApproveDesignDto
{
    [MaxLength(2000)]
    public string? ComentariosCliente { get; set; }
}

public sealed class ProyectoSummaryDto
{
    public Guid Id { get; init; }
    public string CodigoProyecto { get; init; } = null!;
    public Guid ClienteId { get; init; }
    public Guid ServicioCatalogoId { get; init; }
    public string NombreProyecto { get; init; } = null!;
    public string DireccionObra { get; init; } = null!;
    public EstadoProyectoEnum Estado { get; init; }
    public decimal PresupuestoTotal { get; init; }
    public DateTime FechaCreacion { get; init; }
    public int TotalArchivos { get; init; }
    public int TotalCuotas { get; init; }
    public decimal MontoPagado { get; init; }
    public bool TieneContrato { get; init; }
}

public sealed class ProyectoDetailDto
{
    public Guid Id { get; init; }
    public string CodigoProyecto { get; init; } = null!;
    public Guid ClienteId { get; init; }
    public Guid ServicioCatalogoId { get; init; }
    public string? ServicioNombre { get; init; }
    public string NombreProyecto { get; init; } = null!;
    public string DescripcionRequerimiento { get; init; } = null!;
    public string? DescripcionTecnica { get; init; }
    public string DireccionObra { get; init; } = null!;
    public decimal PresupuestoTotal { get; init; }
    public EstadoProyectoEnum Estado { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaActualizacion { get; init; }
    public string? ComentariosCliente { get; init; }
    public IReadOnlyList<ArchivoTecnicoDto> ArchivosTecnicos { get; init; } = Array.Empty<ArchivoTecnicoDto>();
    public IReadOnlyList<CuotaPagoDto> Cuotas { get; init; } = Array.Empty<CuotaPagoDto>();
    public ContratoDto? Contrato { get; init; }
}

public sealed class ArchivoTecnicoDto
{
    public Guid Id { get; init; }
    public Guid ProyectoId { get; init; }
    public string NombreArchivo { get; init; } = null!;
    public TipoArchivo TipoArchivo { get; init; }
    public string UrlArchivo { get; init; } = null!;
    public string Version { get; init; } = null!;
    public DateTime FechaSubida { get; init; }
}

public sealed class CuotaInputDto
{
    [Range(1, 999)]
    public int NumeroCuota { get; set; }

    [Required, MaxLength(200)]
    public string Concepto { get; set; } = null!;

    [Range(0.01, 999999999)]
    public decimal Monto { get; set; }

    public DateOnly FechaVencimiento { get; set; }
}

public sealed class SetCustomInstallmentsDto
{
    [Required, MinLength(1)]
    public List<CuotaInputDto> Cuotas { get; set; } = new();
}

public sealed class CuotaPagoDto
{
    public Guid Id { get; init; }
    public Guid ProyectoId { get; init; }
    public int NumeroCuota { get; init; }
    public string Concepto { get; init; } = null!;
    public decimal Monto { get; init; }
    public DateOnly FechaVencimiento { get; init; }
    public EstadoPago EstadoPago { get; init; }
    public DateTime? FechaPago { get; init; }
}

public sealed class SignContractDto
{
    [Required]
    public string FirmaClienteBase64 { get; set; } = null!;

    [MaxLength(100)]
    public string? CoordenadasGps { get; set; }
}

public sealed class ContratoDto
{
    public Guid Id { get; init; }
    public Guid ProyectoId { get; init; }
    public DateTime FechaFirma { get; init; }
    public string IpCliente { get; init; } = null!;
    public string? CoordenadasGps { get; init; }
    public string HashSha256 { get; init; } = null!;
    public string PdfUrl { get; init; } = null!;
    public string? FirmadoPor { get; init; }
}

public sealed class ContractPdfFileDto
{
    public byte[] Content { get; init; } = Array.Empty<byte>();
    public string FileName { get; init; } = "contrato.pdf";
}
