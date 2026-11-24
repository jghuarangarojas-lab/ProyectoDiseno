using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;

namespace MsDelivery.Domain.Abstractions;

public interface IDeliveryRepository
{
    Task<DeliveryOrder?> GetOrderByIdAsync(Guid id, bool includeDriver = false, CancellationToken cancellationToken = default);
    Task<DeliveryOrder?> GetOrderBySaleIdAsync(Guid saleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeliveryOrder>> GetOrdersAsync(
        DeliveryStatus? status = null,
        Guid? driverId = null,
        DateOnly? deliveryDate = null,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default);
    Task<int> CountOrdersAsync(
        DeliveryStatus? status = null,
        Guid? driverId = null,
        DateOnly? deliveryDate = null,
        CancellationToken cancellationToken = default);
    Task AddOrderAsync(DeliveryOrder order, CancellationToken cancellationToken = default);

    Task<Driver?> GetDriverByIdAsync(Guid id, bool includeOrders = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Driver>> GetDriversAsync(bool? isActive = null, CancellationToken cancellationToken = default);
    Task AddDriverAsync(Driver driver, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DeliveryOrder>> GetActiveOrdersByDriverIdsAsync(
        IReadOnlyCollection<Guid> driverIds,
        CancellationToken cancellationToken = default);

    // ---------- Flota, rutas y última milla ----------

    Task<Vehiculo?> GetVehiculoByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Vehiculo?> GetVehiculoByPlacaAsync(string placa, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Vehiculo>> GetVehiculosAsync(bool? soloDisponibles = null, CancellationToken cancellationToken = default);
    Task AddVehiculoAsync(Vehiculo vehiculo, CancellationToken cancellationToken = default);

    Task<RutaDespacho?> GetRutaByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RutaDespacho>> GetRutasAsync(
        DateOnly? fecha = null,
        Guid? repartidorId = null,
        EstadoRuta? estado = null,
        CancellationToken cancellationToken = default);
    Task AddRutaAsync(RutaDespacho ruta, CancellationToken cancellationToken = default);

    Task<OrdenDespacho?> GetOrdenDespachoByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OrdenDespacho?> GetOrdenDespachoByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrdenDespacho>> GetOrdenesPendientesAsync(string? distrito = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrdenDespacho>> GetOrdenesByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrdenDespacho>> GetOrdenesByRutaIdAsync(Guid rutaId, CancellationToken cancellationToken = default);
    Task AddOrdenDespachoAsync(OrdenDespacho orden, CancellationToken cancellationToken = default);
    Task AddPruebaEntregaAsync(PruebaEntrega prueba, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
