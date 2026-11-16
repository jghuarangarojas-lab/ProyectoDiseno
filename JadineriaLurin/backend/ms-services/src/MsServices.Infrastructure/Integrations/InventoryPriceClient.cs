using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MsServices.Application.Interfaces.External;

namespace MsServices.Infrastructure.Integrations;

/// <summary>
/// Cliente HTTP tolerante a fallos hacia ms-inventory. Se usa solo como
/// enriquecimiento del precio referencial cuando el catálogo local no lo tiene.
/// </summary>
public sealed class InventoryPriceClient : IInventoryPriceClient
{
    public const string HttpClientName = "ms-inventory";

    private readonly HttpClient _http;
    private readonly InventoryOptions _options;
    private readonly ILogger<InventoryPriceClient> _logger;

    public InventoryPriceClient(
        HttpClient http,
        IOptions<InventoryOptions> options,
        ILogger<InventoryPriceClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<decimal?> GetReferentialPriceAsync(
        Guid servicioCatalogoId,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return null;

        try
        {
            var path = _options.PricePath.Replace("{id}", servicioCatalogoId.ToString(), StringComparison.OrdinalIgnoreCase);
            using var response = await _http.GetAsync(path, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (json.RootElement.ValueKind != JsonValueKind.Object)
                return null;

            foreach (var property in new[] { "precio", "precioReferencial", "unitPrice", "price" })
            {
                if (!json.RootElement.TryGetProperty(property, out var value))
                    continue;

                if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number))
                    return decimal.Round(number, 2, MidpointRounding.AwayFromZero);

                if (value.ValueKind == JsonValueKind.String &&
                    decimal.TryParse(value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out number))
                    return decimal.Round(number, 2, MidpointRounding.AwayFromZero);
            }

            return null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "No se pudo consultar el precio en ms-inventory para {ServicioId}.", servicioCatalogoId);
            return null;
        }
    }
}
