using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.Services;
using MsServices.Domain.Abstractions;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Application.Services;

public sealed class CitaService : ICitaService
{
    private readonly ICitaMantenimientoRepository _citas;
    private readonly IProyectoPaisajismoRepository _proyectos;

    public CitaService(ICitaMantenimientoRepository citas, IProyectoPaisajismoRepository proyectos)
    {
        _citas = citas;
        _proyectos = proyectos;
    }

    public async Task<IReadOnlyList<CitaCalendarioDto>> ListAsync(
        DateTime? start,
        DateTime? end,
        Guid? jardineroId,
        TipoServicioMantenimiento? tipoServicio,
        EstadoPagoCita? estadoPago,
        CancellationToken cancellationToken = default)
    {
        if (start.HasValue && end.HasValue && end <= start)
            throw new DomainException("La fecha de fin del rango debe ser posterior a la fecha de inicio.");

        var citas = await _citas.ListAsync(
            start.HasValue ? NormalizarUtc(start.Value) : null,
            end.HasValue ? NormalizarUtc(end.Value) : null,
            jardineroId,
            tipoServicio,
            estadoPago,
            cancellationToken);

        return citas.Select(c => c.ToDto()).ToList();
    }

    public async Task<CitaCalendarioDto> CreateAsync(
        CreateCitaDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.ProyectoId is { } proyectoId && proyectoId != Guid.Empty)
        {
            _ = await _proyectos.GetByIdAsync(proyectoId, cancellationToken)
                ?? throw new NotFoundException($"No existe el proyecto {proyectoId}.");
        }

        var inicio = NormalizarUtc(dto.FechaInicio);
        var fin = NormalizarUtc(dto.FechaFin);

        var conflicto = await _citas.GetConflictingAppointmentAsync(
            dto.JardineroId,
            inicio,
            fin,
            excludeCitaId: null,
            cancellationToken);

        if (conflicto is not null)
            throw new ConflictException(
                $"El jardinero {dto.JardineroId} ya tiene una cita activa ({conflicto.TipoServicio}) " +
                $"de {conflicto.FechaInicio:yyyy-MM-dd HH:mm} a {conflicto.FechaFin:yyyy-MM-dd HH:mm} UTC " +
                $"(cita {conflicto.Id}). Reprograne la visita o asigne otro técnico.");

        var cita = CitaMantenimiento.Crear(
            dto.ClienteId,
            dto.ProyectoId,
            dto.JardineroId,
            dto.TipoServicio,
            inicio,
            fin,
            dto.Direccion,
            dto.EstadoPago,
            DateTime.UtcNow);

        await _citas.AddAsync(cita, cancellationToken);
        await _citas.SaveChangesAsync(cancellationToken);

        return cita.ToDto();
    }

    public async Task<CitaCalendarioDto> UpdateStatusAsync(
        Guid id,
        UpdateCitaStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        var cita = await _citas.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"No existe la cita {id}.");

        cita.ActualizarEstado(dto.EstadoCita, dto.EstadoPago, dto.NotasCampo, DateTime.UtcNow);
        await _citas.SaveChangesAsync(cancellationToken);

        return cita.ToDto();
    }

    private static DateTime NormalizarUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
