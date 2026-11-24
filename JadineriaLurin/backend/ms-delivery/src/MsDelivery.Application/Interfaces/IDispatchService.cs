using MsDelivery.Application.DTOs;

namespace MsDelivery.Application.Interfaces;

/// <summary>Casos de uso de flota, consolidación de rutas y última milla.</summary>
public interface IDispatchService
{
    Task<IReadOnlyList<VehiculoDto>> GetVehiculosAsync(bool? soloDisponibles = null, CancellationToken cancellationToken = default);
    Task<VehiculoDto> CreateVehiculoAsync(CreateVehiculoDto request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrdenDespachoDto>> GetOrdenesPendientesAsync(string? distrito = null, CancellationToken cancellationToken = default);
    Task<OrdenDespachoDto> CreateOrdenFromSaleAsync(CreateOrdenFromSaleDto request, CancellationToken cancellationToken = default);

    Task<RutaDetailDto> CreateRutaAsync(CreateRutaDespachoDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RutaSummaryDto>> GetRutasAsync(DateOnly? fecha = null, Guid? repartidorId = null, string? estado = null, CancellationToken cancellationToken = default);
    Task<RutaDetailDto?> GetRutaAsync(Guid rutaId, CancellationToken cancellationToken = default);
    Task<RutaDetailDto> ReorderStopsAsync(Guid rutaId, ReorderStopsDto request, CancellationToken cancellationToken = default);

    Task<OrdenDespachoDto> StartTransitAsync(Guid ordenId, CancellationToken cancellationToken = default);
    Task<OrdenDespachoDto> RegisterPodAsync(Guid ordenId, RegisterPodDto request, CancellationToken cancellationToken = default);
    Task<OrdenDespachoDto> RegisterFailedDeliveryAsync(Guid ordenId, RegisterFailedDeliveryDto request, CancellationToken cancellationToken = default);
}
