using System.IO.Compression;
using System.Net;
using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Application.Exceptions;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Infrastructure.Sunat;

/// <summary>
/// Adaptador HTTP real hacia el OSE/PSE de SUNAT. Envía el XML UBL 2.1 firmado
/// que ya está guardado en el comprobante y lee el CDR (XML suelto o ZIP).
/// </summary>
public sealed class SunatBillingService : ISunatBillingService
{
    public const string HttpClientName = "sunat-ose";

    private readonly TimeSpan _timeoutEnvio;
    private readonly HttpClient _httpClient;
    private readonly SunatOptions _options;
    private readonly ILogger<SunatBillingService> _logger;

    public SunatBillingService(
        IHttpClientFactory httpClientFactory,
        IOptions<SunatOptions> options,
        ILogger<SunatBillingService> logger)
    {
        _options = options.Value;
        _timeoutEnvio = TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSeconds, 1, 120));
        _httpClient = httpClientFactory.CreateClient(HttpClientName);
        _httpClient.Timeout = _timeoutEnvio;
        _logger = logger;
    }

    public async Task<SunatSendResult> SendAsync(
        Comprobante comprobante,
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(venta);

        if (_options.ForceContingency)
        {
            return new SunatSendResult(
                EstadoSunat.EnContingencia,
                "SUNAT no respondió dentro del tiempo esperado (contingencia forzada).",
                TimedOut: true);
        }

        var endpoint = _options.OseEndpoint;
        if (string.IsNullOrWhiteSpace(endpoint))
            throw new IntegrationException("No se configuró Sunat:OseEndpoint para el envío real.");

        if (string.IsNullOrWhiteSpace(comprobante.XmlContent))
            throw new ComprobanteInvalidoException(
                "El comprobante no tiene XML firmado para enviar a SUNAT.");

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Content = new StringContent(comprobante.XmlContent, Encoding.UTF8, "application/xml");

        if (!string.IsNullOrWhiteSpace(_options.OseToken))
        {
            var token = _options.OseToken.Trim();
            var esquema = token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                || token.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase)
                ? token
                : "Bearer " + token;
            request.Headers.TryAddWithoutValidation("Authorization", esquema);
        }

        if (!string.IsNullOrWhiteSpace(_options.Environment))
            request.Headers.TryAddWithoutValidation("X-Sunat-Environment", _options.Environment.Trim());

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Timeout ({Timeout}) enviando {Comprobante} a SUNAT.", _timeoutEnvio, comprobante.NumeroCompleto);
            return Contingencia(
                $"SUNAT no respondió dentro de {_options.TimeoutSeconds} segundos. Comprobante en contingencia.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Fallo de red enviando {Comprobante} a SUNAT.", comprobante.NumeroCompleto);
            return Contingencia("No se pudo conectar con el OSE de SUNAT. Comprobante en contingencia.");
        }

        using (response)
        {
            var contenido = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            if (response.StatusCode is HttpStatusCode.InternalServerError
                or HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout)
            {
                return Contingencia($"El OSE de SUNAT respondió HTTP {(int)response.StatusCode}. Comprobante en contingencia.");
            }

            var cdr = ExtraerCdr(contenido);
            if (!response.IsSuccessStatusCode)
            {
                return new SunatSendResult(
                    EstadoSunat.Rechazado,
                    string.IsNullOrWhiteSpace(cdr)
                        ? $"SUNAT rechazó el comprobante (HTTP {(int)response.StatusCode})."
                        : cdr,
                    TimedOut: false);
            }

            if (string.IsNullOrWhiteSpace(cdr))
                return Contingencia("SUNAT respondió sin CDR legible. Comprobante en contingencia.");

            var codigo = LeerCodigoRespuesta(cdr);
            return codigo == "0"
                ? new SunatSendResult(EstadoSunat.Aceptado, cdr, TimedOut: false)
                : new SunatSendResult(
                    EstadoSunat.Rechazado,
                    cdr,
                    TimedOut: false);
        }
    }

    private static SunatSendResult Contingencia(string motivo) =>
        new(EstadoSunat.EnContingencia, motivo, TimedOut: true);

    private static string ExtraerCdr(byte[] contenido)
    {
        if (contenido.Length == 0)
            return string.Empty;

        // Los OSE devuelven el CDR dentro de un ZIP con un .xml.
        if (contenido.Length > 2 && contenido[0] == (byte)'P' && contenido[1] == (byte)'K')
        {
            using var stream = new MemoryStream(contenido);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            var entrada = zip.Entries.FirstOrDefault(e =>
                e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                ?? zip.Entries.FirstOrDefault();

            if (entrada is not null)
            {
                using var lector = new StreamReader(entrada.Open(), Encoding.UTF8);
                return lector.ReadToEnd();
            }
        }

        var texto = Encoding.UTF8.GetString(contenido);
        return texto.TrimStart().StartsWith('<') ? texto : string.Empty;
    }

    private static string? LeerCodigoRespuesta(string cdr)
    {
        try
        {
            var documento = XDocument.Parse(cdr);
            return documento.Descendants()
                .FirstOrDefault(elemento => elemento.Name.LocalName == "ResponseCode")
                ?.Value
                .Trim();
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
    }
}
