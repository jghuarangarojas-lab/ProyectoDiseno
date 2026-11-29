using System.Net.Http.Json;
using System.Text.Json;
using Iot.Application.Interfaces.External;
using Microsoft.Extensions.Logging;

namespace Iot.Infrastructure.External;

/// <summary>
/// Cliente del endpoint automático de ms-irrigation invocado por la regla de 3 lecturas.
/// </summary>
public sealed class IrrigationTriggerClient : IIrrigationTriggerClient
{
    private const string AutomaticOrdersPath = "api/irrigation/orders/automatic";
    private const int MaxErrorLength = 300;

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly ILogger<IrrigationTriggerClient> _logger;

    public IrrigationTriggerClient(HttpClient httpClient, ILogger<IrrigationTriggerClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<AutomaticIrrigationResult> TriggerAutomaticAsync(
        AutomaticIrrigationOrder order,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            sectorId = order.SectorId,
            codigoSector = order.CodigoSector,
            humedadDetectada = order.HumedadDetectada,
            lecturasConsecutivas = order.LecturasConsecutivas
        };

        using var response = await _httpClient.PostAsJsonAsync(
            AutomaticOrdersPath,
            payload,
            SerializerOptions,
            cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            var suppressed = TryReadSuppressed(body);
            var orderId = TryExtractOrderId(body);

            if (suppressed)
            {
                _logger.LogInformation(
                    "Orden automática de riego suprimida para el sector '{Sector}' por gracia tras detención manual",
                    order.CodigoSector);
                return new AutomaticIrrigationResult(true, null, null, Suppressed: true);
            }

            _logger.LogInformation(
                "Orden automática de riego aceptada para el sector '{Sector}' (orden {OrderId})",
                order.CodigoSector,
                orderId);
            return new AutomaticIrrigationResult(true, orderId, null);
        }

        var error = Truncate($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}: {body}");
        _logger.LogWarning(
            "ms-irrigation rechazó la orden automática para el sector '{Sector}': {Error}",
            order.CodigoSector,
            error);
        return new AutomaticIrrigationResult(false, null, error);
    }

    private static bool TryReadSuppressed(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (document.RootElement.TryGetProperty("estadoOrden", out var state) &&
                state.ValueKind == JsonValueKind.String &&
                string.Equals(state.GetString(), "SuprimidaGraciaDetencion", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return document.RootElement.TryGetProperty("suppressed", out var flag) &&
                   flag.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static Guid? TryExtractOrderId(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "id", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.String &&
                    Guid.TryParse(property.Value.GetString(), out var id))
                {
                    return id;
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static string Truncate(string value)
    {
        if (value.Length <= MaxErrorLength)
        {
            return value;
        }

        return string.Concat(value.AsSpan(0, MaxErrorLength), "...");
    }
}
