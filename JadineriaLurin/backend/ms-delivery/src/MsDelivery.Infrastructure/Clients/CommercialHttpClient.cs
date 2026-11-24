using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MsDelivery.Application.Abstractions;

namespace MsDelivery.Infrastructure.Clients;

/// <summary>
/// Cliente HTTP hacia ms-commercial (http://ms-commercial:8005). Se usa para
/// enriquecer las órdenes creadas desde una venta con los datos del cliente.
/// Las fallas de integración no bloquean la creación de la orden.
/// </summary>
public sealed class CommercialHttpClient : ICommercialClient
{
    public const string HttpClientName = "ms-commercial";

    private readonly HttpClient _httpClient;
    private readonly ILogger<CommercialHttpClient> _logger;
    private readonly ServiceJwtTokenProvider _tokenProvider;

    public CommercialHttpClient(
        HttpClient httpClient,
        ILogger<CommercialHttpClient> logger,
        ServiceJwtTokenProvider tokenProvider)
    {
        _httpClient = httpClient;
        _logger = logger;
        _tokenProvider = tokenProvider;
    }

    public async Task<SaleInfoDto?> GetSaleAsync(Guid ventaId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, $"api/commercial/sales/{ventaId}");
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer", _tokenProvider.GetToken());

            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "ms-commercial devolvió HTTP {StatusCode} al consultar la venta {VentaId}. " +
                    "Si es 401, revisa que Jwt:SecretKey coincida entre ms-delivery y ms-commercial.",
                    (int)response.StatusCode, ventaId);
                return null;
            }

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(cancellationToken));
            var root = document.RootElement;

            return new SaleInfoDto(
                ventaId,
                ReadString(root, "clienteNombre", "customerName", "cliente", "nombreCliente"),
                ReadString(root, "clienteTelefono", "customerPhone", "telefono", "phone"),
                ReadString(root, "proyectoId", "projectId"));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "No se pudo consultar la venta {VentaId} en ms-commercial.", ventaId);
            return null;
        }
    }

    private static string? ReadString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (!root.TryGetProperty(name, out var property))
                continue;

            if (property.ValueKind == JsonValueKind.String)
                return property.GetString();

            if (property.ValueKind == JsonValueKind.Number || property.ValueKind == JsonValueKind.True || property.ValueKind == JsonValueKind.False)
                return property.ToString();
        }

        return null;
    }
}
