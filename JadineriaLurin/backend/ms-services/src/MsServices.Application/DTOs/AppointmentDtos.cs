using System.ComponentModel.DataAnnotations;
using MsServices.Domain.Enums;

namespace MsServices.Application.DTOs;

public sealed class CreateCitaDto
{
    public Guid ClienteId { get; set; }
    public Guid? ProyectoId { get; set; }
    public Guid JardineroId { get; set; }

    public TipoServicioMantenimiento TipoServicio { get; set; }

    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }

    [Required, MaxLength(300)]
    public string Direccion { get; set; } = null!;

    public EstadoPagoCita EstadoPago { get; set; } = EstadoPagoCita.Pendiente;
}

public sealed class UpdateCitaStatusDto
{
    public EstadoCita EstadoCita { get; set; }
    public EstadoPagoCita? EstadoPago { get; set; }

    [MaxLength(2000)]
    public string? NotasCampo { get; set; }
}

public sealed class CitaCalendarioDto
{
    public Guid Id { get; init; }
    public Guid ClienteId { get; init; }
    public Guid? ProyectoId { get; init; }
    public Guid JardineroId { get; init; }
    public TipoServicioMantenimiento TipoServicio { get; init; }
    public DateTime FechaInicio { get; init; }
    public DateTime FechaFin { get; init; }
    public string Direccion { get; init; } = null!;
    public EstadoPagoCita EstadoPago { get; init; }
    public EstadoCita EstadoCita { get; init; }
    public string? NotasCampo { get; init; }
}
