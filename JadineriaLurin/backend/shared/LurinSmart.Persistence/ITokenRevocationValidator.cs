namespace LurinSmart.Persistence;

public sealed record TokenRevocationResult(bool IsRevoked, string? Reason)
{
    public static TokenRevocationResult Valid { get; } = new(false, null);

    public static TokenRevocationResult Revoked(string reason) => new(true, reason);
}

/// <summary>
/// Valida que el jti del token siga vigente consultando a ms-auth, que es la
/// autoridad que revoca sesiones al desactivar o eliminar usuarios.
/// </summary>
public interface ITokenRevocationValidator
{
    Task<TokenRevocationResult> ValidateAsync(
        string jti,
        string? subject,
        CancellationToken cancellationToken = default);
}
