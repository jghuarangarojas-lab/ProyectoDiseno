using System.Collections.Concurrent;

namespace MsCommercial.Application.Abstractions;

/// <summary>
/// Semáforos por clave de idempotencia. Debe registrarse como singleton para
/// que dos peticiones concurrentes del mismo carrito se serialicen.
/// </summary>
public interface IIdempotencyLocks
{
    SemaphoreSlim Get(string key);
}

public sealed class InMemoryIdempotencyLocks : IIdempotencyLocks
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);

    public SemaphoreSlim Get(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
    }
}
