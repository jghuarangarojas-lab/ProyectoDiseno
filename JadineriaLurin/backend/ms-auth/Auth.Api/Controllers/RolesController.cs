using Auth.Application.DTOs;
using Auth.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth/roles")]
[Produces("application/json")]
[Authorize(Roles = "ADMIN")]
public class RolesController : ControllerBase
{
    private readonly IAuthManagementService _managementService;

    public RolesController(IAuthManagementService managementService)
    {
        _managementService = managementService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<RolDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RolDetailDto>>> GetRoles(CancellationToken cancellationToken)
    {
        return Ok(await _managementService.GetRolesAsync(cancellationToken));
    }

    /// <summary>Catálogo completo de permisos, incluso si ningún rol los tiene asignados.</summary>
    [HttpGet("permissions-catalog")]
    [ProducesResponseType(typeof(List<PermisoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PermisoDto>>> GetPermissionsCatalog(CancellationToken cancellationToken)
    {
        return Ok(await _managementService.GetPermissionsAsync(cancellationToken));
    }

    [HttpPut("{id:guid}/permissions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePermissions(
        Guid id,
        [FromBody] UpdateRolePermissionsDto request,
        CancellationToken cancellationToken)
    {
        await _managementService.UpdateRolePermissionsAsync(id, request, cancellationToken);
        return Ok(new { Message = "Matriz de permisos actualizada correctamente." });
    }
}
