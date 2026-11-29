using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace LurinSmart.Persistence;

public static class InternalServiceTokenConstants
{
    public const string HeaderName = "X-Internal-Service-Token";
    public const string AuthenticationScheme = "InternalServiceToken";
}

/// <summary>
/// Autentica llamadas service-to-service mediante el token interno compartido.
/// Se coloca DESPUÉS de UseAuthentication para que las peticiones de usuario
/// conserven su JWT; si llega el header interno válido, se sustituye la
/// identidad por una identidad de servicio con todos los permisos de plataforma.
///
/// Es la contrapartida de la introspección: el mismo secreto que autoriza a un
/// microservicio a preguntar por un jti autoriza sus llamadas internas.
/// </summary>
public sealed class InternalServiceAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly PlatformSecurityOptions _options;

    public InternalServiceAuthenticationMiddleware(
        RequestDelegate next,
        IOptions<PlatformSecurityOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var provided = context.Request.Headers[InternalServiceTokenConstants.HeaderName].ToString();
        if (!string.IsNullOrWhiteSpace(provided) && IsValid(provided))
        {
            var identity = new ClaimsIdentity(
                InternalServiceTokenConstants.AuthenticationScheme);

            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "internal-service"));
            identity.AddClaim(new Claim(ClaimTypes.Role, "ADMIN"));

            foreach (var permission in PlatformPolicyNames.All)
                identity.AddClaim(new Claim("permission", permission));

            context.User = new ClaimsPrincipal(identity);
        }

        await _next(context);
    }

    private bool IsValid(string provided)
    {
        var expected = string.IsNullOrWhiteSpace(_options.ServiceToken)
            ? "DEV_INTERNAL_SERVICE_TOKEN_CAMBIAR"
            : _options.ServiceToken;

        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
    }
}

public static class InternalServiceAuthenticationExtensions
{
    /// <summary>Registra la identidad de servicio antes de UseAuthorization.</summary>
    public static IApplicationBuilder UseInternalServiceAuthentication(this IApplicationBuilder app) =>
        app.UseMiddleware<InternalServiceAuthenticationMiddleware>();
}
