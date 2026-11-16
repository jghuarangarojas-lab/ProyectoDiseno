using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Application.Services;

public sealed class CashRegisterService : ICashRegisterService
{
    private readonly ICajaTurnoRepository _repository;

    public CashRegisterService(ICajaTurnoRepository repository)
    {
        _repository = repository;
    }

    public async Task<CajaTurnoDto?> GetCurrentAsync(Guid cajeroId, CancellationToken cancellationToken = default)
    {
        if (cajeroId == Guid.Empty)
            throw new CommercialDomainException("No se pudo identificar al cajero autenticado.");

        var caja = await _repository.GetOpenByCajeroAsync(cajeroId, cancellationToken);
        return caja is null ? null : Map(caja);
    }

    public async Task<CajaTurnoDto> OpenAsync(
        Guid cajeroId,
        OpenCashRegisterDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (cajeroId == Guid.Empty)
            throw new CommercialDomainException("No se pudo identificar al cajero autenticado.");

        var existing = await _repository.GetOpenByCajeroAsync(cajeroId, cancellationToken);
        if (existing is not null)
            throw new CajaYaAbiertaException(cajeroId, existing.Id);

        var caja = CajaTurno.Abrir(cajeroId, request.MontoInicial);
        await _repository.AddAsync(caja, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return Map(caja);
    }

    public async Task<CajaTurnoDto> CloseAsync(
        Guid cajeroId,
        Guid cajaId,
        CloseCashRegisterDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var caja = await _repository.GetByIdAsync(cajaId, cancellationToken)
            ?? throw new CajaTurnoNotFoundException(cajaId);

        if (caja.CajeroId != cajeroId)
            throw new CommercialDomainException("No puede cerrar una caja que pertenece a otro cajero.");

        caja.Cerrar(request.MontoFinalReal);

        await _repository.SaveChangesAsync(cancellationToken);
        return Map(caja);
    }

    private static CajaTurnoDto Map(CajaTurno caja) => new(
        caja.Id,
        caja.CajeroId,
        caja.FechaApertura,
        caja.FechaCierre,
        caja.MontoInicial,
        caja.TotalVentasEfectivo,
        caja.TotalVentasDigital,
        caja.TotalVentas,
        caja.MontoEsperadoEfectivo,
        caja.MontoFinalReal,
        caja.Diferencia,
        caja.Estado.ToCode());
}
