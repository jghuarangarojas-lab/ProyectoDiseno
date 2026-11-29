using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Exceptions;

namespace MsCommercial.Infrastructure.Clients;

/// <summary>Cliente HTTP tipado hacia ms-inventory (catálogo y descuento de stock).</summary>
public sealed class InventoryHttpClient : IInventoryClient
{
    public const string HttpClientName = "ms-inventory";
    private const int PageSize = 100;
    private const int MaxPages = 20;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryHttpClient> _logger;

    public InventoryHttpClient(
        IHttpClientFactory httpClientFactory,
        ILogger<InventoryHttpClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientName);
        _logger = logger;
    }

    public async Task<IReadOnlyList<InventoryProduct>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = new List<InventoryProduct>();

        for (var page = 1; page <= MaxPages; page++)
        {
            List<ProductResponse>? response;

            try
            {
                response = await _httpClient.GetFromJsonAsync<List<ProductResponse>>(
                    $"api/inventory/products?page={page}&pageSize={PageSize}",
                    JsonOptions,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                throw new IntegrationException(
                    "No se pudo consultar el catálogo de ms-inventory.", ex);
            }

            if (response is null || response.Count == 0)
                break;

            products.AddRange(response.Select(item => new InventoryProduct(
                item.Id,
                item.Sku,
                item.CommonName,
                item.Category,
                item.StockAvailable,
                item.ImageUrl)));

            if (response.Count < PageSize)
                break;
        }

        return products;
    }

    public async Task DeductStockAsync(
        Guid productoId,
        int cantidad,
        string motivo,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;

        try
        {
            response = await _httpClient.PostAsJsonAsync(
                "api/inventory/stock/deduct",
                new { productId = productoId, quantity = cantidad, reason = motivo },
                JsonOptions,
                cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new IntegrationException(
                "No se pudo comunicar con ms-inventory para descontar el stock.", ex);
        }

        if (response.IsSuccessStatusCode)
            return;

        var detail = await ReadProblemDetailAsync(response, cancellationToken);

        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound)
        {
            throw new IntegrationException(detail
                ?? $"ms-inventory rechazó el descuento de stock del producto '{productoId}'.");
        }

        _logger.LogError(
            "ms-inventory respondió {StatusCode} al descontar stock del producto {ProductId}: {Detail}",
            (int)response.StatusCode, productoId, detail);

        throw new IntegrationException(
            detail ?? $"ms-inventory rechazó el descuento de stock (HTTP {(int)response.StatusCode}).");
    }

    public async Task<IReadOnlyList<InventoryStockLineResult>> DeductStockBatchAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockItem> items,
        string? concurrencyToken = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
            throw new IntegrationException("El lote de descuento de stock está vacío.");

        // Contrato de ms-inventory: DeductStockBatchDto { ventaId, items[],
        // concurrencyToken }. El token xmin se valida con UPDATE condicional.
        var payload = new
        {
            ventaId,
            concurrencyToken,
            items = items.Select(item => new
            {
                productoId = item.ProductoId,
                tipoItem = item.TipoItem,
                cantidad = item.Cantidad
            }).ToList()
        };

        using var response = await PostBatchAsync(
            "api/inventory/stock/deduct",
            payload,
            "descontar el stock por lote",
            cancellationToken);

        var body = await response.Content.ReadFromJsonAsync<BatchResultResponse>(JsonOptions, cancellationToken);
        return (body?.Items ?? []).Select(item => new InventoryStockLineResult(
            item.ProductoId,
            item.TipoItem,
            item.Cantidad,
            item.CodigoLote,
            item.ConcurrencyToken)).ToList();
    }

    public async Task ReleaseStockAsync(
        Guid ventaId,
        IReadOnlyList<InventoryStockItem> items,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
            throw new IntegrationException("El lote de compensación de stock está vacío.");

        // Mismo lote/cantidades que se descontaron (ReleaseStockBatchDto).
        // codigoLote permite reintegrar al lote exacto, aunque haya quedado Agotado.
        var payload = new
        {
            ventaId,
            items = items.Select(item => new
            {
                productoId = item.ProductoId,
                tipoItem = item.TipoItem,
                cantidad = item.Cantidad,
                codigoLote = item.CodigoLote
            }).ToList()
        };

        await PostBatchAsync(
            "api/inventory/stock/release",
            payload,
            "compensar el stock descontado",
            cancellationToken);
    }

    private async Task<HttpResponseMessage> PostBatchAsync(
        string path,
        object payload,
        string operacion,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.PostAsJsonAsync(path, payload, JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new IntegrationException(
                $"No se pudo comunicar con ms-inventory para {operacion}.", ex);
        }

        if (response.IsSuccessStatusCode)
            return response;

        var detail = await ReadProblemDetailAsync(response, cancellationToken);

        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            throw new IntegrationException(detail ?? $"ms-inventory rechazó la solicitud para {operacion}.");

        _logger.LogError(
            "ms-inventory respondió {StatusCode} al intentar {Operacion}: {Detail}",
            (int)response.StatusCode, operacion, detail);

        throw new IntegrationException(
            detail ?? $"ms-inventory rechazó la solicitud para {operacion} (HTTP {(int)response.StatusCode}).");
    }

    private static async Task<string?> ReadProblemDetailAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(body))
                return null;

            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("detail", out var detail))
                return detail.GetString();

            if (document.RootElement.TryGetProperty("message", out var message))
                return message.GetString();
        }
        catch (JsonException)
        {
            // Respuesta no JSON: se ignora y se usa el mensaje genérico.
        }

        return null;
    }

    private sealed record BatchResultResponse(IReadOnlyList<BatchItemResponse> Items);

    private sealed record BatchItemResponse(
        Guid ProductoId,
        string TipoItem,
        decimal Cantidad,
        string? CodigoLote,
        string? ConcurrencyToken);

    private sealed record ProductResponse(
        Guid Id,
        string Sku,
        string CommonName,
        string? ImageUrl,
        string Category,
        decimal StockAvailable,
        decimal StockMinimum);
}
