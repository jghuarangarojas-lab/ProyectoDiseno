using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Domain.Entities;

/// <summary>Agregado raíz de una visita de mantenimiento asignada a un jardinero.</summary>
public class CitaMantenimiento
{
    private static readonly Dictionary<EstadoCita, EstadoCita[]> TransicionesPermitidas = new()
    {
        [EstadoCita.Programada] = new[] { EstadoCita.EnProceso, EstadoCita.Completada, EstadoCita.Cancelada },
        [EstadoCita.EnProceso] = new[] { EstadoCita.Completada, EstadoCita.Cancelada },
        [EstadoCita.Completada] = Array.Empty<EstadoCita>(),
        [EstadoCita.Cancelada] = Array.Empty<EstadoCita>()
    };

    public Guid Id { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid? ProyectoId { get; private set; }
    public Guid JardineroId { get; private set; }
    public TipoServicioMantenimiento TipoServicio { get; private set; }
    public DateTime FechaInicio { get; private set; }
    public DateTime FechaFin { get; private set; }
    public string Direccion { get; private set; } = null!;
    public EstadoPagoCita EstadoPago { get; private set; }
    public EstadoCita EstadoCita { get; private set; }
    public string? NotasCampo { get; private set; }
    public DateTime FechaCreacion { get; private set; }
    public DateTime FechaActualizacion { get; private set; }

    private CitaMantenimiento()
    {
    }

    public static CitaMantenimiento Crear(
        Guid clienteId,
        Guid? proyectoId,
        Guid jardineroId,
        TipoServicioMantenimiento tipoServicio,
        DateTime fechaInicio,
        DateTime fechaFin,
        string direccion,
        EstadoPagoCita estadoPago,
        DateTime ahora)
    {
        if (clienteId == Guid.Empty)
            throw new DomainException("El cliente de la cita es obligatorio.");

        if (jardineroId == Guid.Empty)
            throw new DomainException("El jardinero asignado es obligatorio.");

        if (fechaInicio == default || fechaFin == default)
            throw new DomainException("La cita debe tener fecha de inicio y fin.");

        if (fechaFin <= fechaInicio)
            throw new DomainException("La fecha de fin debe ser posterior a la fecha de inicio.");

        if (string.IsNullOrWhiteSpace(direccion))
            throw new DomainException("La dirección de la visita es obligatoria.");

        return new CitaMantenimiento
        {
            Id = Guid.NewGuid(),
            ClienteId = clienteId,
            ProyectoId = proyectoId is { } id && id != Guid.Empty ? id : null,
            JardineroId = jardineroId,
            TipoServicio = tipoServicio,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            Direccion = direccion.Trim(),
            EstadoPago = estadoPago,
            EstadoCita = EstadoCita.Programada,
            FechaCreacion = ahora,
            FechaActualizacion = ahora
        };
    }

    public bool EstaActiva => EstadoCita != EstadoCita.Cancelada;

    /// <summary>Indica si esta cita activa se cruza con el intervalo propuesto.</summary>
    public bool SeCruzaCon(DateTime inicio, DateTime fin) =>
        EstaActiva && FechaInicio < fin && FechaFin > inicio;

    public void ActualizarEstado(
        EstadoCita nuevoEstado,
        EstadoPagoCita? nuevoEstadoPago,
        string? notasCampo,
        DateTime fechaActualizacion)
    {
        if (nuevoEstado != EstadoCita)
        {
            if (!TransicionesPermitidas[EstadoCita].Contains(nuevoEstado))
                throw new DomainException(
                    $"No se puede cambiar la cita de {EstadoCita} a {nuevoEstado}. " +
                    $"Estados permitidos: {(TransicionesPermitidas[EstadoCita].Length == 0 ? "ninguno (estado final)" : string.Join(", ", TransicionesPermitidas[EstadoCita]))}.");

            EstadoCita = nuevoEstado;
        }

        if (nuevoEstadoPago.HasValue)
            EstadoPago = nuevoEstadoPago.Value;

        if (notasCampo is not null)
            NotasCampo = string.IsNullOrWhiteSpace(notasCampo) ? null : notasCampo.Trim();

        FechaActualizacion = fechaActualizacion;
    }

    /// <summary>Reprograma la visita validando el nuevo intervalo.</summary>
    public void Reprogramar(DateTime nuevaFechaInicio, DateTime nuevaFechaFin, DateTime fechaActualizacion)
    {
        if (EstadoCita is EstadoCita.Completada or EstadoCita.Cancelada)
            throw new DomainException($"No se puede reprogramar una cita en estado {EstadoCita}.");

        if (nuevaFechaFin <= nuevaFechaInicio)
            throw new DomainException("La fecha de fin debe ser posterior a la fecha de inicio.");

        FechaInicio = nuevaFechaInicio;
        FechaFin = nuevaFechaFin;
        FechaActualizacion = fechaActualizacion;
    }
}
