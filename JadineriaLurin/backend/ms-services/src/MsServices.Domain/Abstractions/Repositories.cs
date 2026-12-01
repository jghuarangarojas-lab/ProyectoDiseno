using MsServices.Domain.Entities;
using MsServices.Domain.Enums;

namespace MsServices.Domain.Abstractions;

public interface IServicioCatalogoRepository
{
    Task<IReadOnlyList<ServicioCatalogo>> ListAsync(bool onlyActive, CancellationToken cancellationToken = default);

    Task<ServicioCatalogo?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(ServicioCatalogo servicio, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IProyectoPaisajismoRepository
{
    Task<ProyectoPaisajismo?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProyectoPaisajismo>> ListAsync(
        EstadoProyectoEnum? estado,
        Guid? clienteId,
        CancellationToken cancellationToken = default);

    Task<CuotaPago?> GetCuotaByIdAsync(Guid cuotaId, CancellationToken cancellationToken = default);

    Task AddAsync(ProyectoPaisajismo proyecto, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICitaMantenimientoRepository
{
    Task<CitaMantenimiento?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CitaMantenimiento>> ListAsync(
        DateTime? start,
        DateTime? end,
        Guid? jardineroId,
        TipoServicioMantenimiento? tipoServicio,
        EstadoPagoCita? estadoPago,
        CancellationToken cancellationToken = default);

    Task<CitaMantenimiento?> GetConflictingAppointmentAsync(
        Guid jardineroId,
        DateTime fechaInicio,
        DateTime fechaFin,
        Guid? excludeCitaId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserta la cita dentro de una transacción serializable y revalida que el
    /// jardinero no tenga otra visita activa en ese horario. Devuelve la cita en
    /// conflicto (sin insertar) o <c>null</c> si el registro se completó.
    /// </summary>
    Task<CitaMantenimiento?> CreateIfNoConflictAsync(
        CitaMantenimiento cita,
        CancellationToken cancellationToken = default);

    Task AddAsync(CitaMantenimiento cita, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
