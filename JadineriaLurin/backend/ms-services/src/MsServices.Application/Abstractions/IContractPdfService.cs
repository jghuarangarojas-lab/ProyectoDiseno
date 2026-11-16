using MsServices.Domain.Entities;

namespace MsServices.Application.Abstractions;

/// <summary>Genera el PDF formal del contrato con QuestPDF.</summary>
public interface IContractPdfService
{
    Task<byte[]> GenerateAsync(
        ProyectoPaisajismo proyecto,
        byte[] firmaCliente,
        string? firmadoPor,
        CancellationToken cancellationToken = default);
}
