using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using MsServices.Domain.Abstractions;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Infrastructure.Persistence.Repositories;

public sealed class ServicioCatalogoRepository : IServicioCatalogoRepository
{
    private readonly ServicesDbContext _db;

    public ServicioCatalogoRepository(ServicesDbContext db) => _db = db;

    public async Task<IReadOnlyList<ServicioCatalogo>> ListAsync(
        bool onlyActive,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ServicioCatalogo> query = _db.ServiciosCatalogo.AsNoTracking();

        if (onlyActive)
            query = query.Where(x => x.Activo);

        return await query
            .OrderBy(x => x.Categoria)
            .ThenBy(x => x.Nombre)
            .ToListAsync(cancellationToken);
    }

    public Task<ServicioCatalogo?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.ServiciosCatalogo.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task AddAsync(ServicioCatalogo servicio, CancellationToken cancellationToken = default) =>
        _db.ServiciosCatalogo.AddAsync(servicio, cancellationToken).AsTask();

    public Task<bool> AnyAsync(CancellationToken cancellationToken = default) =>
        _db.ServiciosCatalogo.AnyAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}

public sealed class ProyectoPaisajismoRepository : IProyectoPaisajismoRepository
{
    private readonly ServicesDbContext _db;

    public ProyectoPaisajismoRepository(ServicesDbContext db) => _db = db;

    public Task<ProyectoPaisajismo?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.ProyectosPaisajismo
            .Include(x => x.ServicioCatalogo)
            .Include(x => x.ArchivosTecnicos)
            .Include(x => x.Cuotas)
            .Include(x => x.Contrato)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProyectoPaisajismo>> ListAsync(
        EstadoProyectoEnum? estado,
        Guid? clienteId,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ProyectoPaisajismo> query = _db.ProyectosPaisajismo
            .AsNoTracking()
            .Include(x => x.ArchivosTecnicos)
            .Include(x => x.Cuotas)
            .Include(x => x.Contrato);

        if (estado.HasValue)
            query = query.Where(x => x.Estado == estado.Value);

        if (clienteId.HasValue)
            query = query.Where(x => x.ClienteId == clienteId.Value);

        return await query
            .OrderByDescending(x => x.FechaCreacion)
            .ToListAsync(cancellationToken);
    }

    public Task<CuotaPago?> GetCuotaByIdAsync(Guid cuotaId, CancellationToken cancellationToken = default) =>
        _db.CuotasPago
            .Include(x => x.Proyecto)
            .FirstOrDefaultAsync(x => x.Id == cuotaId, cancellationToken);

    public Task AddAsync(ProyectoPaisajismo proyecto, CancellationToken cancellationToken = default) =>
        _db.ProyectosPaisajismo.AddAsync(proyecto, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}

public sealed class CitaMantenimientoRepository : ICitaMantenimientoRepository
{
    private readonly ServicesDbContext _db;

    public CitaMantenimientoRepository(ServicesDbContext db) => _db = db;

    public Task<CitaMantenimiento?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.CitasMantenimiento.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CitaMantenimiento>> ListAsync(
        DateTime? start,
        DateTime? end,
        Guid? jardineroId,
        TipoServicioMantenimiento? tipoServicio,
        EstadoPagoCita? estadoPago,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CitaMantenimiento> query = _db.CitasMantenimiento.AsNoTracking();

        if (start.HasValue)
            query = query.Where(x => x.FechaFin >= start.Value);

        if (end.HasValue)
            query = query.Where(x => x.FechaInicio <= end.Value);

        if (jardineroId.HasValue)
            query = query.Where(x => x.JardineroId == jardineroId.Value);

        if (tipoServicio.HasValue)
            query = query.Where(x => x.TipoServicio == tipoServicio.Value);

        if (estadoPago.HasValue)
            query = query.Where(x => x.EstadoPago == estadoPago.Value);

        return await query
            .OrderBy(x => x.FechaInicio)
            .ToListAsync(cancellationToken);
    }

    public Task<CitaMantenimiento?> GetConflictingAppointmentAsync(
        Guid jardineroId,
        DateTime fechaInicio,
        DateTime fechaFin,
        Guid? excludeCitaId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<CitaMantenimiento> query = _db.CitasMantenimiento
            .AsNoTracking()
            .Where(x =>
                x.JardineroId == jardineroId &&
                x.EstadoCita != EstadoCita.Cancelada &&
                x.FechaInicio < fechaFin &&
                x.FechaFin > fechaInicio);

        if (excludeCitaId.HasValue)
            query = query.Where(x => x.Id != excludeCitaId.Value);

        return query
            .OrderBy(x => x.FechaInicio)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CitaMantenimiento?> CreateIfNoConflictAsync(
        CitaMantenimiento cita,
        CancellationToken cancellationToken = default)
    {
        const int maxIntentos = 3;

        for (var intento = 1; ; intento++)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var conflicto = await GetConflictingAppointmentAsync(
                    cita.JardineroId,
                    cita.FechaInicio,
                    cita.FechaFin,
                    excludeCitaId: null,
                    cancellationToken);

                if (conflicto is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return conflicto;
                }

                _db.CitasMantenimiento.Add(cita);
                await _db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return null;
            }
            catch (Exception ex) when (EsConflictoDeSerializacion(ex))
            {
                // PostgreSQL aborta una de las transacciones cuando dos lecturas
                // serializables detectan la misma "fila fantasma" (el horario).
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // La transacción ya fue abortada por el motor.
                }

                if (intento >= maxIntentos)
                {
                    throw new ConflictException(
                        "Otro usuario está registrando una cita para este jardinero. " +
                        "Verifica la agenda e intenta nuevamente.");
                }

                _db.ChangeTracker.Clear();
            }
        }
    }

    private static bool EsConflictoDeSerializacion(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            // 40001 = serialization_failure, 40P01 = deadlock_detected.
            if (current is DbException { SqlState: "40001" or "40P01" })
                return true;
        }

        return false;
    }

    public Task AddAsync(CitaMantenimiento cita, CancellationToken cancellationToken = default) =>
        _db.CitasMantenimiento.AddAsync(cita, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
