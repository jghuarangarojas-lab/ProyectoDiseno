using Auth.Api.Extensions;
using Auth.Application.DTOs;
using Auth.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IAuthManagementService _managementService;

    public AuthController(IAuthService authService, IAuthManagementService managementService)
    {
        _authService = authService;
        _managementService = managementService;
    }

    /// <summary>Autentica un usuario y devuelve un JWT con roles y permisos.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(
            request,
            GetClientIp(),
            Request.Headers["User-Agent"].ToString(),
            cancellationToken);
        return Ok(response);
    }

    /// <summary>Revoca la sesión asociada al claim `jti` del token actual.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _managementService.RevokeSessionAsync(User.GetJwtId() ?? string.Empty, cancellationToken);
        return Ok(new { Message = "Sesión cerrada y token revocado." });
    }

    /// <summary>Devuelve el perfil del usuario autenticado.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken)
    {
        var profile = await _managementService.GetProfileAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    /// <summary>Actualiza los datos personales del usuario autenticado.</summary>
    [HttpPatch("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(
        [FromBody] UpdateOwnProfileDto request,
        CancellationToken cancellationToken)
    {
        await _managementService.UpdateOwnProfileAsync(User.GetUserId(), request, cancellationToken);
        return Ok(await _managementService.GetProfileAsync(User.GetUserId(), cancellationToken));
    }

    /// <summary>Cambia la contraseña del usuario autenticado.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request, CancellationToken cancellationToken)
    {
        await _managementService.ChangePasswordAsync(User.GetUserId(), request, cancellationToken);
        return Ok(new { Message = "Contraseña actualizada correctamente." });
    }

    /// <summary>Solicita un token de recuperación de contraseña (vigencia 15 minutos).</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request, GetClientIp(), cancellationToken);
        return Accepted(new { Message = "Si el correo existe, se envió un código de recuperación." });
    }

    /// <summary>Restablece la contraseña usando el token recibido por correo.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _authService.ResetPasswordAsync(request, cancellationToken);
        return Ok(new { Message = "Contraseña actualizada correctamente." });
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
