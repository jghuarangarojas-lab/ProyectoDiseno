using Microsoft.EntityFrameworkCore;
using MsServices.Domain.Abstractions;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;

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

    public Task AddAsync(CitaMantenimiento cita, CancellationToken cancellationToken = default) =>
        _db.CitasMantenimiento.AddAsync(cita, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
