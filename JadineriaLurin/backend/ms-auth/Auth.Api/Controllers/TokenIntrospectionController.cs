using System.Security.Cryptography;
using System.Text;
using Auth.Infrastructure.Persistence;
using LurinSmart.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Auth.Api.Controllers;

/// <summary>
/// Endpoint interno de introspección: los otros 6 microservicios consultan aquí
/// el estado vivo de la sesión antes de aceptar un JWT firmado. ms-auth es la
/// autoridad que revoca sesiones al desactivar/eliminar usuarios.
/// </summary>
[ApiController]
[Route("api/auth/token")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class TokenIntrospectionController : ControllerBase
{
    private readonly AuthDbContext _dbContext;
    private readonly PlatformSecurityOptions _options;

    public TokenIntrospectionController(
        AuthDbContext dbContext,
        IOptions<PlatformSecurityOptions> options)
    {
        _dbContext = dbContext;
        _options = options.Value;
    }

    [HttpPost("introspect")]
    public async Task<IActionResult> Introspect(
        [FromBody] TokenIntrospectionRequest request,
        CancellationToken cancellationToken)
    {
        var internalCaller = HasValidServiceToken();
        if (!internalCaller)
            return Unauthorized(new { active = false, reason = "Token de servicio inválido." });

        if (request is null || string.IsNullOrWhiteSpace(request.Jti))
            return Ok(new { active = false, reason = "El token no incluye jti." });

        var revoked = await _dbContext.SesionesAuditoria
            .AsNoTracking()
            .AnyAsync(
                session => session.TokenJwtId == request.Jti && session.Revocado,
                cancellationToken);

        if (revoked)
            return Ok(new { active = false, reason = "La sesión fue revocada." });

        // Los tokens service-to-service usan un sub sintético que no existe en
        // auth.users; se aceptan únicamente cuando la llama trae el token interno.
        var isServiceIdentity = string.Equals(
            request.Subject,
            _options.ServiceSubject,
            StringComparison.OrdinalIgnoreCase);

        if (!isServiceIdentity && Guid.TryParse(request.Subject, out var publicId))
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .Where(u => u.PublicId == publicId)
                .Select(u => new { u.IsActive, u.Estado })
                .FirstOrDefaultAsync(cancellationToken);

            if (user is null || !user.IsActive || user.Estado != Domain.Enums.UsuarioEstado.Activo)
                return Ok(new { active = false, reason = "El usuario no está activo o no existe." });
        }

        return Ok(new { active = true, reason = (string?)null });
    }

    private bool HasValidServiceToken()
    {
        var provided = Request.Headers["X-Internal-Service-Token"].ToString();
        if (string.IsNullOrWhiteSpace(provided))
            return false;

        var expected = string.IsNullOrWhiteSpace(_options.ServiceToken)
            ? "DEV_INTERNAL_SERVICE_TOKEN_CAMBIAR"
            : _options.ServiceToken;

        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
    }
}

public sealed class TokenIntrospectionRequest
{
    public string? Jti { get; set; }
    public string? Subject { get; set; }
}
