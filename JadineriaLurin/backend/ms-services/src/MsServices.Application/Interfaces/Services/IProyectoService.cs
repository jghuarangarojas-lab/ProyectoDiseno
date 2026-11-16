using MsServices.Application.DTOs;
using MsServices.Domain.Enums;

namespace MsServices.Application.Interfaces.Services;

public interface IProyectoService
{
    Task<ProyectoDetailDto> CreateAsync(CreateProyectoDto dto, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProyectoSummaryDto>> ListAsync(
        EstadoProyectoEnum? estado,
        Guid? clienteId,
        CancellationToken cancellationToken = default);

    Task<ProyectoDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProyectoDetailDto> UpdateProposalAsync(
        Guid id,
        UpdateProposalDto dto,
        CancellationToken cancellationToken = default);

    Task<ProyectoDetailDto> ApproveDesignAsync(
        Guid id,
        ApproveDesignDto dto,
        CancellationToken cancellationToken = default);

    Task<ArchivoTecnicoDto> AddFileAsync(
        Guid projectId,
        TipoArchivo tipoArchivo,
        string version,
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivoTecnicoDto>> ListFilesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CuotaPagoDto>> SetInstallmentsAsync(
        Guid projectId,
        SetCustomInstallmentsDto dto,
        CancellationToken cancellationToken = default);

    Task<CuotaPagoDto> PayInstallmentAsync(
        Guid cuotaId,
        CancellationToken cancellationToken = default);

    Task<ContratoDto> SignContractAsync(
        Guid projectId,
        SignContractDto dto,
        string clientIp,
        string? signedBy,
        CancellationToken cancellationToken = default);

    Task<ContractPdfFileDto> GetContractPdfAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}
