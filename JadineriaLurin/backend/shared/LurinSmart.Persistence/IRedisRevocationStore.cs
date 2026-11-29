namespace LurinSmart.Persistence;

/// <summary>
/// Caché distribuida de sesiones revocadas. ms-auth escribe el jti al revocar;
/// los 7 servicios lo consultan antes de la introspección para que la decisión
/// sea inmediata incluso con varias réplicas.
/// </summary>
public interface IRedisRevocationStore
{
    bool IsEnabled { get; }

    Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default);

    Task MarkRevokedAsync(string jti, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
}
