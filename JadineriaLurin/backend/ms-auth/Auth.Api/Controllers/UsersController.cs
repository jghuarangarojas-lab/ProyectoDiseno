using Auth.Api.Extensions;
using Auth.Application.DTOs;
using Auth.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth/users")]
[Produces("application/json")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IAuthManagementService _managementService;

    public UsersController(IAuthManagementService managementService)
    {
        _managementService = managementService;
    }

    [HttpGet]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(typeof(List<UsuarioSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UsuarioSummaryDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? rol,
        [FromQuery] string? estado,
        CancellationToken cancellationToken)
    {
        return Ok(await _managementService.GetUsersAsync(search, rol, estado, cancellationToken));
    }

    /// <summary>Endpoint interno para poblar selectores de jardineros y repartidores.</summary>
    [Authorize(Roles = "ADMIN")]
    [HttpGet("by-role/{roleCode}")]
    [ProducesResponseType(typeof(List<UserLookupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserLookupDto>>> GetByRole(string roleCode, CancellationToken cancellationToken)
    {
        return Ok(await _managementService.GetUsersByRoleAsync(roleCode, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUsuarioDto request, CancellationToken cancellationToken)
    {
        var id = await _managementService.CreateUserAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetUsers), new { id }, new { id });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUsuarioDto request, CancellationToken cancellationToken)
    {
        await _managementService.UpdateUserAsync(id, User.GetUserId(), request, cancellationToken);
        return Ok(new { Message = "Usuario actualizado correctamente." });
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateUserStatusDto request, CancellationToken cancellationToken)
    {
        await _managementService.UpdateUserStatusAsync(id, User.GetUserId(), request, cancellationToken);
        return Ok(new { Message = "Estado del usuario actualizado correctamente." });
    }

    /// <summary>
    /// Devuelve los permisos heredados, los ajustes concretos y el resultado efectivo
    /// para un usuario. Los ajustes Grant/Deny se aplican sobre los permisos del rol.
    /// </summary>
    [HttpGet("{id:guid}/permissions")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(typeof(UsuarioPermisosDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UsuarioPermisosDto>> GetPermissions(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _managementService.GetUserPermissionsAsync(id, cancellationToken));
    }

    /// <summary>Reemplaza los ajustes de permisos de un usuario y revoca sus sesiones.</summary>
    [HttpPut("{id:guid}/permissions")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePermissions(
        Guid id,
        [FromBody] UpdateUsuarioPermisosDto request,
        CancellationToken cancellationToken)
    {
        await _managementService.UpdateUserPermissionsAsync(id, request, cancellationToken);
        return Ok(new { Message = "Permisos del usuario actualizados. Debe iniciar sesión nuevamente." });
    }

    /// <summary>Elimina un usuario. Un ADMIN no puede eliminarse a sí mismo ni al último administrador activo.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _managementService.DeleteUserAsync(id, User.GetUserId(), cancellationToken);
        return Ok(new { Message = "Usuario eliminado correctamente." });
    }

    /// <summary>Recuperación manual: genera un token y envía el correo de restablecimiento.</summary>
    [HttpPost("{id:guid}/recover-password")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RecoverPassword(Guid id, CancellationToken cancellationToken)
    {
        await _managementService.SendPasswordRecoveryAsync(id, GetClientIp(), cancellationToken);
        return Ok(new { Message = "Correo de recuperación enviado al usuario." });
    }

    private string GetClientIp()
    {
        var forwarded = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            return forwarded.Split(',')[0].Trim();
        }

        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }
}
