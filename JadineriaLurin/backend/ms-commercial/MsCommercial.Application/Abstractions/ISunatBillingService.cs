using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Application.Abstractions;

public sealed record SunatSendResult(EstadoSunat Estado, string CdrResponse, bool TimedOut);

/// <summary>Adaptador de envío a SUNAT (OSE/PSE). La implementación por defecto simula el CDR.</summary>
public interface ISunatBillingService
{
    Task<SunatSendResult> SendAsync(
        Comprobante comprobante,
        Venta venta,
        CancellationToken cancellationToken = default);
}
