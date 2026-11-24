using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Auth.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? principal.FindFirstValue("sub");

        if (Guid.TryParse(raw, out var id))
        {
            return id;
        }

        // Compatibilidad con tokens legacy emitidos antes de migrar a PublicId.
        if (int.TryParse(raw, out var legacyId) && legacyId > 0)
        {
            return Guid.Parse($"00000000-0000-0000-0000-{legacyId:X12}");
        }

        throw new UnauthorizedAccessException("El token no contiene un identificador de usuario válido.");
    }

    public static string? GetJwtId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(JwtRegisteredClaimNames.Jti)
        ?? principal.FindFirstValue("jti");
}
