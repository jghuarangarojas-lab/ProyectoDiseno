using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Sunat;

/// <summary>
/// Simulador realista de OSE/PSE SUNAT. Devuelve un CDR con código 0 (aceptado) o
/// marca contingencia si el servicio no responde, permitiendo demostrar el reenvío.
/// </summary>
public sealed class MockSunatBillingService : ISunatBillingService
{
    private readonly SunatOptions _options;

    public MockSunatBillingService(IOptions<SunatOptions> options)
    {
        _options = options.Value;
    }

    public async Task<SunatSendResult> SendAsync(
        Comprobante comprobante,
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(venta);

        if (_options.SimulatedLatencyMs > 0)
            await Task.Delay(_options.SimulatedLatencyMs, cancellationToken);

        if (_options.ForceContingency)
        {
            return new SunatSendResult(
                EstadoSunat.EnContingencia,
                "El servicio de SUNAT no respondió dentro del tiempo esperado (simulación). Comprobante en contingencia.",
                TimedOut: true);
        }

        if (_options.RejectionRate > 0 && Random.Shared.NextDouble() < _options.RejectionRate)
        {
            return new SunatSendResult(
                EstadoSunat.Rechazado,
                BuildCdr(comprobante, "2326", "El comprobante fue rechazado por validación tributaria (simulación)."),
                TimedOut: false);
        }

        return new SunatSendResult(
            EstadoSunat.Aceptado,
            BuildCdr(comprobante, "0", "El comprobante ha sido aceptado."),
            TimedOut: false);
    }

    private static string BuildCdr(Comprobante comprobante, string code, string description)
    {
        var now = DateTime.UtcNow;

        return $"""
            <ApplicationResponse xmlns="urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2"
                                 xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2"
                                 xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">
              <cbc:ID>{Guid.NewGuid()}</cbc:ID>
              <cbc:IssueDate>{now:yyyy-MM-dd}</cbc:IssueDate>
              <cbc:IssueTime>{now:HH:mm:ss}</cbc:IssueTime>
              <cac:DocumentResponse>
                <cac:Response>
                  <cbc:ReferenceID>{comprobante.Serie}-{comprobante.NumeroCorrelativo:00000000}</cbc:ReferenceID>
                  <cbc:ResponseCode>{code}</cbc:ResponseCode>
                  <cbc:Description>{System.Security.SecurityElement.Escape(description)}</cbc:Description>
                </cac:Response>
              </cac:DocumentResponse>
            </ApplicationResponse>
            """;
    }
}
