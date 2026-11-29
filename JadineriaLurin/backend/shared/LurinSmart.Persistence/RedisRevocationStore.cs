using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace LurinSmart.Persistence;

/// <summary>
/// Implementación Redis de la caché de revocación. La ausencia de Redis no
/// invalida la seguridad: la introspección contra ms-auth sigue siendo la
/// autoridad y mantiene su política FailClosed.
/// </summary>
public sealed class RedisRevocationStore : IRedisRevocationStore, IDisposable
{
    internal const string KeyPrefix = "revoked:jti:";

    private readonly string? _connectionString;
    private readonly ILogger<RedisRevocationStore> _logger;
    private readonly object _sync = new();
    private ConnectionMultiplexer? _connection;
    private DateTimeOffset _nextRetryUtc;

    public RedisRevocationStore(
        IOptions<PlatformSecurityOptions> options,
        ILogger<RedisRevocationStore> logger)
    {
        var configured = options.Value.RedisConnectionString;
        _connectionString = string.IsNullOrWhiteSpace(configured)
            ? Environment.GetEnvironmentVariable("REDIS_CONNECTION")
            : configured;
        _logger = logger;
    }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(_connectionString);

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default)
    {
        var database = TryGetDatabase();
        if (database is null || string.IsNullOrWhiteSpace(jti))
        {
            return false;
        }

        try
        {
            return await database.KeyExistsAsync(BuildKey(jti));
        }
        catch (Exception exception)
        {
            Warn(exception);
            return false;
        }
    }

    public async Task MarkRevokedAsync(
        string jti,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        var database = TryGetDatabase();
        if (database is null || string.IsNullOrWhiteSpace(jti))
        {
            return;
        }

        var ttl = expiresAt - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero)
        {
            return;
        }

        try
        {
            await database.StringSetAsync(BuildKey(jti), "1", ttl);
        }
        catch (Exception exception)
        {
            Warn(exception);
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _connection?.Dispose();
            _connection = null;
        }
    }

    private static string BuildKey(string jti) => KeyPrefix + jti.Trim();

    private IDatabase? TryGetDatabase()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return null;
        }

        lock (_sync)
        {
            if (_connection is { IsConnected: true })
            {
                return _connection.GetDatabase();
            }

            if (DateTimeOffset.UtcNow < _nextRetryUtc)
            {
                return null;
            }

            try
            {
                _connection = ConnectionMultiplexer.Connect(_connectionString);
                return _connection.GetDatabase();
            }
            catch (Exception exception)
            {
                // Redis puede arrancar después del servicio: reintentar periódicamente
                // para que una revocación posterior sí se comparta.
                _nextRetryUtc = DateTimeOffset.UtcNow.AddSeconds(10);
                Warn(exception);
                return null;
            }
        }
    }

    private void Warn(Exception exception)
    {
        _logger.LogWarning(
            exception,
            "Redis de revocación no disponible; se continúa con la introspección de ms-auth.");
    }
}
