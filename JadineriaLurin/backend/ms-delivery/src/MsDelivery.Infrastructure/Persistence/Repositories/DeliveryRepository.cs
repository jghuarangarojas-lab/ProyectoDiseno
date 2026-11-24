using Microsoft.EntityFrameworkCore;
using MsDelivery.Domain.Abstractions;
using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;
using MsDelivery.Infrastructure.Persistence;

namespace MsDelivery.Infrastructure.Persistence.Repositories;

public sealed class DeliveryRepository : IDeliveryRepository
{
    private readonly DeliveryDbContext _dbContext;

    public DeliveryRepository(DeliveryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<DeliveryOrder?> GetOrderByIdAsync(
        Guid id,
        bool includeDriver = false,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.DeliveryOrders.AsQueryable();

        if (includeDriver)
            query = query.Include(o => o.Driver);

        return query.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public Task<DeliveryOrder?> GetOrderBySaleIdAsync(Guid saleId, CancellationToken cancellationToken = default) =>
        _dbContext.DeliveryOrders
            .FirstOrDefaultAsync(o => o.SaleId == saleId, cancellationToken);

    public async Task<IReadOnlyList<DeliveryOrder>> GetOrdersAsync(
        DeliveryStatus? status = null,
        Guid? driverId = null,
        DateOnly? deliveryDate = null,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = BuildOrdersQuery(status, driverId, deliveryDate);

        return await query
            .AsNoTracking()
            .OrderBy(o => o.DeliveryDate)
            .ThenBy(o => o.DeliveryTime)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountOrdersAsync(
        DeliveryStatus? status = null,
        Guid? driverId = null,
        DateOnly? deliveryDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = BuildOrdersQuery(status, driverId, deliveryDate);
        return await query.AsNoTracking().CountAsync(cancellationToken);
    }

    public Task AddOrderAsync(DeliveryOrder order, CancellationToken cancellationToken = default) =>
        _dbContext.DeliveryOrders.AddAsync(order, cancellationToken).AsTask();

    public Task<Driver?> GetDriverByIdAsync(
        Guid id,
        bool includeOrders = false,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Drivers.AsQueryable();

        if (includeOrders)
            query = query.Include(d => d.Orders);

        return query.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Driver>> GetDriversAsync(
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Drivers.AsNoTracking().AsQueryable();

        if (isActive.HasValue)
            query = query.Where(d => d.IsActive == isActive.Value);

        return await query
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);
    }

    public Task AddDriverAsync(Driver driver, CancellationToken cancellationToken = default) =>
        _dbContext.Drivers.AddAsync(driver, cancellationToken).AsTask();

    public async Task<IReadOnlyList<DeliveryOrder>> GetActiveOrdersByDriverIdsAsync(
        IReadOnlyCollection<Guid> driverIds,
        CancellationToken cancellationToken = default)
    {
        if (driverIds.Count == 0)
            return Array.Empty<DeliveryOrder>();

        return await _dbContext.DeliveryOrders
            .AsNoTracking()
            .Where(o => o.DriverId.HasValue
                && driverIds.Contains(o.DriverId.Value)
                && (o.Status == DeliveryStatus.Pending || o.Status == DeliveryStatus.Dispatched))
            .ToListAsync(cancellationToken);
    }

    // ---------- Flota, rutas y última milla ----------

    public Task<Vehiculo?> GetVehiculoByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Vehiculos.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public Task<Vehiculo?> GetVehiculoByPlacaAsync(string placa, CancellationToken cancellationToken = default) =>
        _dbContext.Vehiculos.FirstOrDefaultAsync(
            v => v.Placa.ToUpper() == placa.ToUpper(), cancellationToken);

    public async Task<IReadOnlyList<Vehiculo>> GetVehiculosAsync(
        bool? soloDisponibles = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Vehiculos.AsNoTracking().AsQueryable();

        if (soloDisponibles == true)
            query = query.Where(v => v.Activo && v.Estado == EstadoVehiculo.Disponible);

        return await query.OrderBy(v => v.Placa).ToListAsync(cancellationToken);
    }

    public Task AddVehiculoAsync(Vehiculo vehiculo, CancellationToken cancellationToken = default) =>
        _dbContext.Vehiculos.AddAsync(vehiculo, cancellationToken).AsTask();

    public async Task<RutaDespacho?> GetRutaByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _dbContext.RutasDespacho
            .Include(r => r.Vehiculo)
            .Include(r => r.Ordenes)
                .ThenInclude(o => o.PruebaEntrega)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<RutaDespacho>> GetRutasAsync(
        DateOnly? fecha = null,
        Guid? repartidorId = null,
        EstadoRuta? estado = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.RutasDespacho
            .AsNoTracking()
            .Include(r => r.Vehiculo)
            .Include(r => r.Ordenes)
            .AsQueryable();

        if (fecha.HasValue)
            query = query.Where(r => r.FechaDespacho == fecha.Value);

        if (repartidorId.HasValue)
            query = query.Where(r => r.RepartidorId == repartidorId.Value);

        if (estado.HasValue)
            query = query.Where(r => r.EstadoRuta == estado.Value);

        return await query
            .OrderBy(r => r.FechaDespacho)
            .ThenBy(r => r.CodigoRuta)
            .ToListAsync(cancellationToken);
    }

    public Task AddRutaAsync(RutaDespacho ruta, CancellationToken cancellationToken = default) =>
        _dbContext.RutasDespacho.AddAsync(ruta, cancellationToken).AsTask();

    public async Task<OrdenDespacho?> GetOrdenDespachoByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _dbContext.OrdenesDespacho
            .Include(o => o.PruebaEntrega)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<OrdenDespacho?> GetOrdenDespachoByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default) =>
        _dbContext.OrdenesDespacho.FirstOrDefaultAsync(o => o.VentaId == ventaId, cancellationToken);

    public async Task<IReadOnlyList<OrdenDespacho>> GetOrdenesPendientesAsync(
        string? distrito = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.OrdenesDespacho
            .AsNoTracking()
            .Where(o => o.Estado == EstadoOrdenDespacho.PendienteConsolidacion);

        if (!string.IsNullOrWhiteSpace(distrito))
            query = query.Where(o => o.Distrito.ToLower() == distrito.Trim().ToLower());

        return await query
            .OrderBy(o => o.Distrito)
            .ThenBy(o => o.ClienteNombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrdenDespacho>> GetOrdenesByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return Array.Empty<OrdenDespacho>();

        return await _dbContext.OrdenesDespacho
            .Where(o => ids.Contains(o.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrdenDespacho>> GetOrdenesByRutaIdAsync(
        Guid rutaId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.OrdenesDespacho
            .Include(o => o.PruebaEntrega)
            .Where(o => o.RutaDespachoId == rutaId)
            .OrderBy(o => o.OrdenSecuencia)
            .ToListAsync(cancellationToken);

    public Task AddOrdenDespachoAsync(OrdenDespacho orden, CancellationToken cancellationToken = default) =>
        _dbContext.OrdenesDespacho.AddAsync(orden, cancellationToken).AsTask();

    public Task AddPruebaEntregaAsync(PruebaEntrega prueba, CancellationToken cancellationToken = default) =>
        _dbContext.PruebasEntrega.AddAsync(prueba, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<DeliveryOrder> BuildOrdersQuery(
        DeliveryStatus? status,
        Guid? driverId,
        DateOnly? deliveryDate)
    {
        // El DTO de listado muestra el nombre del repartidor; sin este Include
        // todas las órdenes aparecen como "Sin asignar" en el Dashboard.
        var query = _dbContext.DeliveryOrders.Include(o => o.Driver).AsQueryable();

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (driverId.HasValue)
            query = query.Where(o => o.DriverId == driverId.Value);

        if (deliveryDate.HasValue)
            query = query.Where(o => o.DeliveryDate == deliveryDate.Value);

        return query;
    }
}
