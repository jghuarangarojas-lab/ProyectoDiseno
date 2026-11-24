using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Exceptions;

namespace MsCommercial.Infrastructure.Clients;

/// <summary>Cliente HTTP tipado hacia ms-delivery (orden logística desde una venta POS).</summary>
public sealed class DeliveryHttpClient : IDeliveryClient
{
    public const string HttpClientName = "ms-delivery";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly ILogger<DeliveryHttpClient> _logger;

    public DeliveryHttpClient(
        IHttpClientFactory httpClientFactory,
        ILogger<DeliveryHttpClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientName);
        _logger = logger;
    }

    public async Task<Guid?> CreateFromSaleAsync(
        DeliveryFromSaleRequest request,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            saleId = request.SaleId,
            phone = request.Phone,
            address = request.Address,
            district = request.District,
            reference = request.Reference,
            notes = request.Notes,
            weightKg = request.WeightKg,
            volumeM3 = request.VolumeM3
        };

        HttpResponseMessage response;

        try
        {
            response = await _httpClient.PostAsJsonAsync(
                "api/delivery/orders/from-sale", payload, JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new IntegrationException("No se pudo comunicar con ms-delivery.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning(
                "ms-delivery rechazó la orden de la venta {SaleId}: HTTP {StatusCode} {Body}",
                request.SaleId, (int)response.StatusCode, body);

            throw new IntegrationException(
                $"ms-delivery rechazó la orden de entrega (HTTP {(int)response.StatusCode}).");
        }

        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (document.RootElement.TryGetProperty("id", out var id)
                && Guid.TryParse(id.GetString(), out var orderId))
            {
                return orderId;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "ms-delivery devolvió una respuesta no JSON para la venta {SaleId}.", request.SaleId);
        }

        return null;
    }
}
