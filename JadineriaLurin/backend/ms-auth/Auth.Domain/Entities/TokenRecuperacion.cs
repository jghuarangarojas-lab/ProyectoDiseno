using System.Security.Cryptography;
using System.Text;
using Auth.Domain.Common;
using Auth.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>
/// Token de recuperación persistido en la tabla dedicada `tokens_recuperacion`.
/// Solo se almacena su hash; el token en claro viaja únicamente en el correo.
/// </summary>
public class TokenRecuperacion : BaseEntity
{
    public int UsuarioId { get; private set; }
    public User Usuario { get; private set; } = null!;

    public string TokenHash { get; private set; } = string.Empty;
    public DateTime FechaExpiracion { get; private set; }
    public bool Usado { get; private set; }
    public string? IpSolicitud { get; private set; }

    public bool EsValido => !Usado && FechaExpiracion > DateTime.UtcNow;

    private TokenRecuperacion()
    {
    }

    /// <summary>Genera un token aleatorio de 64 caracteres hexadecimales.</summary>
    public static string GenerarToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static string HashToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new DomainException("El token de recuperación es obligatorio.");
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }

    public static TokenRecuperacion Crear(
        int usuarioId,
        string token,
        DateTime fechaExpiracion,
        string? ipSolicitud = null)
    {
        if (usuarioId <= 0)
        {
            throw new DomainException("El usuario del token de recuperación es obligatorio.");
        }

        var expirationUtc = fechaExpiracion.Kind switch
        {
            DateTimeKind.Utc => fechaExpiracion,
            DateTimeKind.Local => fechaExpiracion.ToUniversalTime(),
            _ => DateTime.SpecifyKind(fechaExpiracion, DateTimeKind.Utc)
        };

        var ip = ipSolicitud?.Trim();

        return new TokenRecuperacion
        {
            UsuarioId = usuarioId,
            TokenHash = HashToken(token),
            FechaExpiracion = expirationUtc,
            Usado = false,
            IpSolicitud = string.IsNullOrWhiteSpace(ip) ? null : ip[..Math.Min(ip.Length, 45)]
        };
    }

    public bool CoincideCon(string token) => CoincideConHash(HashToken(token));

    public bool CoincideConHash(string tokenHash)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(TokenHash),
            Encoding.UTF8.GetBytes(tokenHash));
    }

    public void MarcarUsado() => Usado = true;
}
