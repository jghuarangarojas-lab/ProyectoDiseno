using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace MsDelivery.Infrastructure.Clients;

/// <summary>
/// Genera un JWT de servicio para las llamadas service-to-service.
/// Firma con la misma sección "Jwt" que ms-auth y ms-commercial (compartida
/// en docker-compose), por lo que el token es válido sin iniciar sesión.
/// Se firma manualmente con HMAC-SHA256 para no agregar dependencias nuevas.
/// </summary>
public sealed class ServiceJwtTokenProvider
{
    // Identidad fija del servicio: no corresponde a ningún usuario real.
    private static readonly Guid ServiceUserId =
        Guid.Parse("99999999-9999-9999-9999-999999999999");

    private static readonly byte[] HeaderBytes =
        Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}");

    private readonly string _issuer;
    private readonly string _audience;
    private readonly byte[] _secret;

    public ServiceJwtTokenProvider(IConfiguration configuration)
    {
        _issuer = configuration["Jwt:Issuer"] ?? "ms-auth";
        _audience = configuration["Jwt:Audience"] ?? "jardineria-lurin";

        var secret = configuration["Jwt:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException(
                "Falta 'Jwt:SecretKey': no se pueden generar tokens service-to-service.");

        _secret = Encoding.UTF8.GetBytes(secret);
    }

    /// <summary>Token de corta duración; se firma en cada llamada para no manejar caché.</summary>
    public string GetToken()
    {
        var ahora = DateTimeOffset.UtcNow;
        var payload = new Dictionary<string, object>
        {
            ["sub"] = ServiceUserId.ToString(),
            ["nameid"] = ServiceUserId.ToString(),
            ["jti"] = Guid.NewGuid().ToString(),
            ["role"] = "ADMIN",
            ["iss"] = _issuer,
            ["aud"] = _audience,
            ["nbf"] = ahora.ToUnixTimeSeconds(),
            ["exp"] = ahora.AddMinutes(5).ToUnixTimeSeconds()
        };

        var headerSegment = Base64Url(HeaderBytes);
        var payloadSegment = Base64Url(JsonSerializer.SerializeToUtf8Bytes(payload));
        var signingInput = $"{headerSegment}.{payloadSegment}";

        using var hmac = new HMACSHA256(_secret);
        var signature = Base64Url(hmac.ComputeHash(Encoding.ASCII.GetBytes(signingInput)));

        return $"{signingInput}.{signature}";
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
