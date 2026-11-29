namespace Auth.Application.Common.Models;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    // Vigencia de una hora: la revocación inmediata la resuelve la
    // introspección de jti contra ms-auth, no la expiración del JWT.
    public int ExpirationMinutes { get; set; } = 60;
}
