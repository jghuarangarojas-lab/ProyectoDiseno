using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Devuelve el id del usuario autenticado (claim `sub` de ms-auth).</summary>
    public static Guid GetCajeroId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue("sub");

        if (Guid.TryParse(raw, out var id))
            return id;

        throw new CommercialDomainException(
            "No se pudo identificar al cajero autenticado: el token no contiene un claim 'sub' válido.");
    }
}
