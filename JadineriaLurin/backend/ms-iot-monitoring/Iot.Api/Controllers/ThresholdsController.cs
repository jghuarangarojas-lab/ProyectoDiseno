using Iot.Application.DTOs.Requests;
using Iot.Application.DTOs.Responses;
using Iot.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Iot.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/thresholds")]
[Produces("application/json")]
public class ThresholdsController : ControllerBase
{
    private readonly IIotMonitoringService _monitoringService;

    public ThresholdsController(IIotMonitoringService monitoringService)
    {
        _monitoringService = monitoringService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<ReglaUmbralSectorDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _monitoringService.GetThresholdsAsync(cancellationToken));
    }

    [HttpPut("{sectorId:guid}")]
    [ProducesResponseType(typeof(ReglaUmbralSectorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid sectorId,
        [FromBody] UpdateUmbralSectorDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _monitoringService.UpdateThresholdAsync(sectorId, dto, cancellationToken));
    }
}
