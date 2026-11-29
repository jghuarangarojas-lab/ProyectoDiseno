using Iot.Application.DTOs.Requests;
using Iot.Application.DTOs.Responses;
using Iot.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Iot.Api.Controllers;

[ApiController]
[Route("api/telemetry")]
[Produces("application/json")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _telemetryService;
    private readonly IIotMonitoringService _monitoringService;

    public TelemetryController(ITelemetryService telemetryService, IIotMonitoringService monitoringService)
    {
        _telemetryService = telemetryService;
        _monitoringService = monitoringService;
    }

    [Authorize]
    [HttpGet("history")]
    [ProducesResponseType(typeof(IReadOnlyCollection<LecturaTelemetricaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] Guid? sectorId,
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var history = await _monitoringService.GetHistoryAsync(sectorId, desde, hasta, limit, cancellationToken);
        return Ok(history);
    }

    [Authorize]
    [HttpGet("latest-by-sector")]
    [ProducesResponseType(typeof(IReadOnlyCollection<SectorTelemetrySummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLatestBySector(CancellationToken cancellationToken)
    {
        var summaries = await _monitoringService.GetLatestBySectorAsync(cancellationToken);
        return Ok(summaries);
    }

    [Authorize(Policy = "iot.write")]
    [HttpPost]
    [ProducesResponseType(typeof(IotDeviceDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Ingest([FromBody] TelemetryInputDto dto, CancellationToken cancellationToken)
    {
        var device = await _telemetryService.ProcessTelemetryAsync(dto, cancellationToken);
        return Accepted(device);
    }

    [Authorize(Policy = "iot.write")]
    [HttpPost("{deviceCode}/unavailable")]
    [ProducesResponseType(typeof(IotDeviceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkUnavailable(
        string deviceCode,
        [FromBody] MarkUnavailableDto dto,
        CancellationToken cancellationToken)
    {
        var reason = dto.Reason ?? "Desconexión reportada manualmente desde el panel de administración.";
        var device = await _telemetryService.HandleDeviceUnavailableAsync(deviceCode, reason, cancellationToken);

        if (device is null)
        {
            return NotFound(new { message = $"No existe ningún dispositivo IoT registrado con código '{deviceCode}'." });
        }

        return Ok(device);
    }
}
