using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Prefijo estable para convertir los ids numéricos de ms-auth a Guid.
    /// ms-auth usa ids enteros (p. ej. "4") mientras ms-commercial trabaja con Guid;
    /// el prefijo garantiza que un mismo usuario produzca siempre el mismo Guid.
    /// </summary>
    private const string CajeroIdPrefix = "00000000-0000-0000-0000-";

    /// <summary>
    /// Devuelve el id del usuario autenticado (claim `sub` de ms-auth).
    /// Acepta tanto GUIDs (tokens de servicio) como ids enteros (usuarios reales).
    /// </summary>
    public static Guid GetCajeroId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(raw))
            throw MissingCajeroId();

        // Los tokens service-to-service y otros sistemas usan un GUID fijo.
        if (Guid.TryParse(raw, out var id))
            return id;

        // Los usuarios reales de ms-auth tienen ids enteros ("4"). Los convertimos
        // a un Guid determinista rellenando con el valor numérico los últimos 12 bytes.
        if (int.TryParse(raw, out var numericId) && numericId > 0)
            return Guid.Parse($"{CajeroIdPrefix}{numericId:X12}");

        throw MissingCajeroId();
    }

    private static CommercialDomainException MissingCajeroId() =>
        new("No se pudo identificar al cajero autenticado: el token no contiene un claim 'sub' válido.");
}
