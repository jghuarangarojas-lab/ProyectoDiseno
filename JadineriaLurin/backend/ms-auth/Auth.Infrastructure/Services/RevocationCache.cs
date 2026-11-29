using System.Collections.Concurrent;
using Auth.Application.Common.Interfaces;
using LurinSmart.Persistence;

namespace Auth.Infrastructure.Services;

/// <summary>
/// Cache positiva de sesiones revocadas. Evita consultar la BD en cada request
/// para tokens que ya fueron revocados; las entradas expiran con el token.
/// </summary>
public sealed class RevocationCache : IRevocationCache
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _entries = new(StringComparer.Ordinal);
    private readonly IRedisRevocationStore _redisStore;

    public RevocationCache(IRedisRevocationStore redisStore)
    {
        _redisStore = redisStore;
    }

    public bool IsRevoked(string jti)
    {
        if (string.IsNullOrWhiteSpace(jti) || !_entries.TryGetValue(jti, out var expiresAt))
        {
            return false;
        }

        if (expiresAt > DateTimeOffset.UtcNow)
        {
            return true;
        }

        _entries.TryRemove(jti, out _);
        return false;
    }

    public void MarkRevoked(string jti, DateTimeOffset expiresAt)
    {
        if (string.IsNullOrWhiteSpace(jti) || expiresAt <= DateTimeOffset.UtcNow)
        {
            return;
        }

        _entries[jti] = expiresAt;

        // Publicar a Redis dentro de la mismo operación: todas las réplicas ven
        // la revocación sin esperar a que expire la caché local de cada una.
        _redisStore.MarkRevokedAsync(jti, expiresAt).GetAwaiter().GetResult();
    }
}
