using MsCommercial.Application.DTOs;

namespace MsCommercial.Application.Interfaces;

public interface ICashRegisterService
{
    Task<CajaTurnoDto?> GetCurrentAsync(Guid cajeroId, CancellationToken cancellationToken = default);
    Task<CajaTurnoDto> OpenAsync(Guid cajeroId, OpenCashRegisterDto request, CancellationToken cancellationToken = default);
    Task<CajaTurnoDto> CloseAsync(Guid cajeroId, Guid cajaId, CloseCashRegisterDto request, CancellationToken cancellationToken = default);
}
