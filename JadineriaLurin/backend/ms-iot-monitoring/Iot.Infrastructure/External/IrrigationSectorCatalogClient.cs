using System.Net.Http.Json;
using Iot.Application.Interfaces.External;
using Microsoft.Extensions.Logging;

namespace Iot.Infrastructure.External;

/// <summary>
/// Catálogo de sectores de ms-irrigation. Permite que una vinculación ESP32
/// indique sólo el código legible (SEC-04) y resuelva el GUID real contra la BD.
/// </summary>
public sealed class IrrigationSectorCatalogClient : IIrrigationSectorCatalog
{
    private const string SectorsPath = "api/irrigation/sectors";

    private readonly HttpClient _httpClient;
    private readonly ILogger<IrrigationSectorCatalogClient> _logger;

    public IrrigationSectorCatalogClient(
        HttpClient httpClient,
        ILogger<IrrigationSectorCatalogClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Guid?> ResolveSectorIdAsync(
        string codigoSector,
        CancellationToken cancellationToken = default)
    {
        var codigo = codigoSector.Trim();
        if (codigo.Length == 0)
        {
            return null;
        }

        try
        {
            var sectors = await _httpClient.GetFromJsonAsync<List<SectorCatalogEntry>>(
                SectorsPath,
                cancellationToken);

            var match = sectors?.FirstOrDefault(item =>
                string.Equals(item.CodigoSector, codigo, StringComparison.OrdinalIgnoreCase));

            return match?.Id;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(
                exception,
                "No se pudo resolver el código de sector '{CodigoSector}' desde ms-irrigation",
                codigo);
            return null;
        }
    }

    private sealed record SectorCatalogEntry(Guid Id, string CodigoSector);
}
