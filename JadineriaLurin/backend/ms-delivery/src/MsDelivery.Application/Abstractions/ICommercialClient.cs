namespace MsDelivery.Application.Abstractions;

public sealed record SaleInfoDto(Guid Id, string? ClienteNombre, string? ClienteTelefono, string? ProyectoId);

/// <summary>Cliente HTTP hacia ms-commercial (consulta de ventas/clientes).</summary>
public interface ICommercialClient
{
    Task<SaleInfoDto?> GetSaleAsync(Guid ventaId, CancellationToken cancellationToken = default);
}
