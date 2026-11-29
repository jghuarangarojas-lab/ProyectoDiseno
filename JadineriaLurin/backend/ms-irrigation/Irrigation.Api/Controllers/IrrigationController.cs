using System.Security.Claims;
using Irrigation.Application.DTOs.Requests;
using Irrigation.Application.DTOs.Responses;
using Irrigation.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Irrigation.Api.Controllers;

[ApiController]
[Route("api/irrigation")]
[Produces("application/json")]
public class IrrigationController : ControllerBase
{
    private readonly IIrrigationService _irrigationService;
    private readonly IIrrigationControlService _controlService;

    public IrrigationController(
        IIrrigationService irrigationService,
        IIrrigationControlService controlService)
    {
        _irrigationService = irrigationService;
        _controlService = controlService;
    }

    // ------------------------------------------------------------------
    // Contrato actual: sectores, bomba y órdenes
    // ------------------------------------------------------------------

    [Authorize(Policy = "irrigation.read")]
    [HttpGet("sectors")]
    [ProducesResponseType(typeof(IReadOnlyCollection<SectorRiegoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSectors(CancellationToken cancellationToken)
    {
        return Ok(await _controlService.GetSectorsAsync(cancellationToken));
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("sectors")]
    [ProducesResponseType(typeof(SectorRiegoDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateSector(
        [FromBody] CreateSectorRiegoDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _controlService.CreateSectorAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetSectors), new { codigo = result.CodigoSector }, result);
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("orders/automatic")]
    [ProducesResponseType(typeof(OrderRequestResultDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartAutomatic(
        [FromBody] TriggerAutoIrrigationDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _controlService.TriggerAutomaticAsync(dto, cancellationToken);
        return Accepted(result);
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("orders/manual")]
    [ProducesResponseType(typeof(OrderRequestResultDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartManual(
        [FromBody] TriggerManualIrrigationDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _controlService.TriggerManualAsync(dto, GetCurrentUserId(), cancellationToken);
        return Accepted(result);
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("sectors/{id:guid}/stop")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> StopSector(Guid id, CancellationToken cancellationToken)
    {
        await _controlService.StopSectorAsync(id, "Detención manual solicitada desde el centro de control.", cancellationToken);
        return Accepted(new { sectorId = id, message = "Comando CLOSE enviado al sector." });
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPatch("sectors/{id:guid}/maintenance-lock")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ToggleMaintenanceLock(
        Guid id,
        [FromBody] ToggleMaintenanceLockDto dto,
        CancellationToken cancellationToken)
    {
        await _controlService.ToggleMaintenanceLockAsync(id, dto.Bloquear, cancellationToken);
        return Ok(new { sectorId = id, bloqueado = dto.Bloquear });
    }

    [Authorize(Policy = "irrigation.read")]
    [HttpGet("pump")]
    [ProducesResponseType(typeof(PumpStatusDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPump(CancellationToken cancellationToken)
    {
        return Ok(await _controlService.GetPumpAsync(cancellationToken));
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPut("pump/config")]
    [ProducesResponseType(typeof(PumpStatusDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePumpConfig(
        [FromBody] PumpConfigUpdateDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _controlService.UpdatePumpConfigAsync(dto, cancellationToken));
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("pump/emergency-stop")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> EmergencyStop(CancellationToken cancellationToken)
    {
        await _controlService.EmergencyStopAsync(cancellationToken);
        return Accepted(new { message = "Parada de emergencia activada." });
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("pump/reset-emergency")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetEmergency(CancellationToken cancellationToken)
    {
        await _controlService.ResetEmergencyAsync(cancellationToken);
        return Ok(new { message = "Bomba restablecida a reposo." });
    }

    [Authorize(Policy = "irrigation.read")]
    [HttpGet("orders")]
    [ProducesResponseType(typeof(IReadOnlyCollection<OrdenRiegoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrders(
        [FromQuery] Guid? sectorId,
        [FromQuery] string? origen,
        [FromQuery] string? estado,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _controlService.GetOrdersAsync(sectorId, origen, estado, limit, cancellationToken));
    }

    // ------------------------------------------------------------------
    // Endpoints legacy conservados para compatibilidad con el dashboard actual
    // ------------------------------------------------------------------

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("start")]
    [ProducesResponseType(typeof(IrrigationActionDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Start([FromBody] StartIrrigationDto dto, CancellationToken cancellationToken)
    {
        var result = await _irrigationService.StartAsync(dto, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(IrrigationActionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelIrrigationDto dto, CancellationToken cancellationToken)
    {
        var result = await _irrigationService.CancelAsync(id, dto, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = "irrigation.write")]
    [HttpPut("{id:guid}/cancellation-reason")]
    [ProducesResponseType(typeof(IrrigationActionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateCancellationReason(
        Guid id,
        [FromBody] UpdateCancellationReasonDto dto,
        CancellationToken cancellationToken)
    {
        var result = await _irrigationService.UpdateCancellationReasonAsync(id, dto, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = "irrigation.read")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(IrrigationActionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _irrigationService.GetByIdAsync(id, cancellationToken);

        if (result is null)
        {
            return NotFound(new { message = $"No existe ninguna acción de riego con id '{id}'." });
        }

        return Ok(result);
    }

    [Authorize(Policy = "irrigation.read")]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<IrrigationActionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByDevice(
        [FromQuery] string deviceId,
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var results = await _irrigationService.GetRecentByDeviceAsync(deviceId, limit, cancellationToken);
        return Ok(results);
    }

    private Guid? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue("userId");

        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
