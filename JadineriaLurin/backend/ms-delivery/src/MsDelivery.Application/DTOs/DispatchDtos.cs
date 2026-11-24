using System.ComponentModel.DataAnnotations;
using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;

namespace MsDelivery.Application.DTOs;

// ----------------------------- Flota -----------------------------

public sealed class CreateVehiculoDto
{
    [Required]
    [MaxLength(20)]
    public string Placa { get; set; } = null!;

    [Required]
    [MaxLength(120)]
    public string MarcaModelo { get; set; } = null!;

    [Range(0.001, double.MaxValue)]
    public decimal CapacidadKg { get; set; }

    [Range(0.001, double.MaxValue)]
    public decimal CapacidadVolumenM3 { get; set; }
}

public sealed record VehiculoDto(
    Guid Id,
    string Placa,
    string MarcaModelo,
    decimal CapacidadKg,
    decimal CapacidadVolumenM3,
    string Estado,
    bool Activo);

// ------------------------- Órdenes / POD -------------------------

public sealed record PruebaEntregaDto(
    Guid Id,
    Guid OrdenDespachoId,
    string FirmaClienteBase64,
    string FotoEvidenciaUrl,
    double Latitud,
    double Longitud,
    DateTime FechaEntrega,
    string ConstanciaPdfUrl,
    string? Observaciones);

public sealed record OrdenDespachoDto(
    Guid Id,
    Guid? RutaDespachoId,
    Guid VentaId,
    Guid? ProyectoId,
    string ClienteNombre,
    string ClienteTelefono,
    string DireccionEntrega,
    string Distrito,
    string? ReferenciaUbicacion,
    string? NotasEspeciales,
    decimal PesoKg,
    decimal VolumenM3,
    int OrdenSecuencia,
    string Estado,
    string? MotivoFallo,
    string? FotoIncidenciaUrl,
    PruebaEntregaDto? PruebaEntrega);

/// <summary>Alta de orden desde venta. Acepta el contrato nuevo y el legacy
/// usado por ms-commercial (saleId/phone/address/district/reference/notes).</summary>
public sealed class CreateOrdenFromSaleDto
{
    public Guid? VentaId { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? ProyectoId { get; set; }
    public string? ClienteNombre { get; set; }
    public string? ClienteTelefono { get; set; }
    public string? Phone { get; set; }
    public string? DireccionEntrega { get; set; }
    public string? Address { get; set; }
    public string? Distrito { get; set; }
    public string? District { get; set; }
    public string? ReferenciaUbicacion { get; set; }
    public string? Reference { get; set; }
    public string? NotasEspeciales { get; set; }
    public string? Notes { get; set; }
    public decimal PesoKg { get; set; }
    public decimal VolumenM3 { get; set; }
    public decimal WeightKg { get; set; }
    public decimal VolumeM3 { get; set; }
}

// ----------------------------- Rutas -----------------------------

public sealed class CreateRutaDespachoDto
{
    [Required]
    public Guid VehiculoId { get; set; }

    [Required]
    public Guid RepartidorId { get; set; }

    [Required]
    public DateOnly FechaDespacho { get; set; }

    [Required]
    [MaxLength(120)]
    public string ZonaDestino { get; set; } = null!;

    [Required]
    [MinLength(1, ErrorMessage = "Debe seleccionar al menos una orden.")]
    public List<Guid> OrdenesIds { get; set; } = new();
}

public sealed record RutaSummaryDto(
    Guid Id,
    string CodigoRuta,
    DateOnly FechaDespacho,
    string ZonaDestino,
    string EstadoRuta,
    Guid VehiculoId,
    string? PlacaVehiculo,
    Guid RepartidorId,
    string? NombreRepartidor,
    int TotalParadas,
    int ParadasCompletadas,
    decimal PesoTotalAsignadoKg,
    decimal VolumenTotalAsignadoM3);

public sealed record RutaDetailDto(
    Guid Id,
    string CodigoRuta,
    DateOnly FechaDespacho,
    string ZonaDestino,
    string EstadoRuta,
    VehiculoDto? Vehiculo,
    RepartidorDto? Repartidor,
    decimal PesoTotalAsignadoKg,
    decimal VolumenTotalAsignadoM3,
    IReadOnlyList<OrdenDespachoDto> Ordenes);

public sealed record RepartidorDto(Guid Id, string Nombre, string Telefono, bool Activo);

public sealed class ReorderStopsDto
{
    [Required]
    [MinLength(1, ErrorMessage = "Debe enviar al menos una parada.")]
    public List<ReorderStopDto> Paradas { get; set; } = new();
}

public sealed class ReorderStopDto
{
    [Required]
    public Guid OrdenDespachoId { get; set; }

    [Range(1, int.MaxValue)]
    public int NuevoOrdenSecuencia { get; set; }
}

// -------------------- Ejecución en campo (POD) -------------------

public sealed class RegisterPodDto
{
    [Required]
    public string FirmaClienteBase64 { get; set; } = null!;

    // Se rellena en el controlador a partir del multipart/form-data.
    public Stream? FotoStream { get; set; }
    public string? FotoFileName { get; set; }

    [Required]
    public double Latitud { get; set; }

    [Required]
    public double Longitud { get; set; }

    [MaxLength(500)]
    public string? Observaciones { get; set; }
}

public sealed class RegisterFailedDeliveryDto
{
    [Required]
    [MaxLength(500)]
    public string MotivoFallo { get; set; } = null!;

    public Stream? FotoStream { get; set; }
    public string? FotoFileName { get; set; }
    public bool Reagendar { get; set; }
}

public static class DispatchMappings
{
    public static VehiculoDto ToDto(this Vehiculo vehiculo) => new(
        vehiculo.Id,
        vehiculo.Placa,
        vehiculo.MarcaModelo,
        vehiculo.CapacidadKg,
        vehiculo.CapacidadVolumenM3,
        vehiculo.Estado.ToCode(),
        vehiculo.Activo);

    public static OrdenDespachoDto ToDto(this OrdenDespacho orden) => new(
        orden.Id,
        orden.RutaDespachoId,
        orden.VentaId,
        orden.ProyectoId,
        orden.ClienteNombre,
        orden.ClienteTelefono,
        orden.DireccionEntrega,
        orden.Distrito,
        orden.ReferenciaUbicacion,
        orden.NotasEspeciales,
        orden.PesoKg,
        orden.VolumenM3,
        orden.OrdenSecuencia,
        orden.Estado.ToCode(),
        orden.MotivoFallo,
        orden.FotoIncidenciaUrl,
        orden.PruebaEntrega is null ? null : new PruebaEntregaDto(
            orden.PruebaEntrega.Id,
            orden.PruebaEntrega.OrdenDespachoId,
            orden.PruebaEntrega.FirmaClienteBase64,
            orden.PruebaEntrega.FotoEvidenciaUrl,
            orden.PruebaEntrega.Latitud,
            orden.PruebaEntrega.Longitud,
            orden.PruebaEntrega.FechaEntrega,
            orden.PruebaEntrega.ConstanciaPdfUrl,
            orden.PruebaEntrega.Observaciones));
}
