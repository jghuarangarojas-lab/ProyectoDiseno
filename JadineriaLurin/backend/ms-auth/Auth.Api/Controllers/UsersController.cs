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
        await _managementService.UpdateUserAsync(id, request, cancellationToken);
        return Ok(new { Message = "Usuario actualizado correctamente." });
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateUserStatusDto request, CancellationToken cancellationToken)
    {
        await _managementService.UpdateUserStatusAsync(id, request, cancellationToken);
        return Ok(new { Message = "Estado del usuario actualizado correctamente." });
    }
}
