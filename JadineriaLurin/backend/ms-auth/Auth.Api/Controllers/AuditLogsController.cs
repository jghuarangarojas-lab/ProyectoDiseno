using Auth.Application.DTOs;
using Auth.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth/audit-logs")]
[Produces("application/json")]
[Authorize(Roles = "ADMIN")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuthManagementService _managementService;

    public AuditLogsController(IAuthManagementService managementService)
    {
        _managementService = managementService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<SesionAuditoriaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SesionAuditoriaDto>>> GetLogs(
        [FromQuery] Guid? usuarioId,
        [FromQuery] bool? exitoso,
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin,
        CancellationToken cancellationToken)
    {
        return Ok(await _managementService.GetAuditLogsAsync(usuarioId, exitoso, fechaInicio, fechaFin, cancellationToken));
    }

    [HttpPatch("{id:guid}/revoke")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        await _managementService.RevokeAuditLogAsync(id, cancellationToken);
        return Ok(new { Message = "Sesión revocada correctamente." });
    }
}
