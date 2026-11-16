namespace MsCommercial.Application.Abstractions;

public sealed record DeliveryFromSaleRequest(
    Guid SaleId,
    string Phone,
    string Address,
    string District,
    string? Reference,
    string? Notes,
    decimal WeightKg,
    decimal VolumeM3);

/// <summary>Cliente tipado hacia ms-delivery (creación automática de la orden logística).</summary>
public interface IDeliveryClient
{
    Task<Guid?> CreateFromSaleAsync(DeliveryFromSaleRequest request, CancellationToken cancellationToken = default);
}
