using MsServices.Application.DTOs;
using MsServices.Domain.Enums;

namespace MsServices.Application.Interfaces.Services;

public interface ICitaService
{
    Task<IReadOnlyList<CitaCalendarioDto>> ListAsync(
        DateTime? start,
        DateTime? end,
        Guid? jardineroId,
        TipoServicioMantenimiento? tipoServicio,
        EstadoPagoCita? estadoPago,
        CancellationToken cancellationToken = default);

    Task<CitaCalendarioDto> CreateAsync(
        CreateCitaDto dto,
        CancellationToken cancellationToken = default);

    Task<CitaCalendarioDto> UpdateStatusAsync(
        Guid id,
        UpdateCitaStatusDto dto,
        CancellationToken cancellationToken = default);
}
