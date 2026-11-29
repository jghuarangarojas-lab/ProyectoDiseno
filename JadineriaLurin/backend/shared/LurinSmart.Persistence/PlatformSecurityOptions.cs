namespace LurinSmart.Persistence;

/// <summary>
/// Configuración compartida para la introspección de tokens y el token interno
/// que autoriza la llamada de los microservicios hacia ms-auth.
/// </summary>
public sealed class PlatformSecurityOptions
{
    public const string SectionName = "PlatformSecurity";

    public string AuthBaseUrl { get; set; } = "http://ms-auth:8001/";
    public string ServiceToken { get; set; } = "DEV_INTERNAL_SERVICE_TOKEN_CAMBIAR";
    public int TimeoutMilliseconds { get; set; } = 1500;
    public bool FailClosed { get; set; } = true;
    public int RevokedCacheTtlMinutes { get; set; } = 10;

    /// <summary>
    /// Cadena de conexión Redis para la caché distribuida de jti revocados.
    /// Si está vacía se usa sólo la caché local/introspección (modo legado).
    /// Variable de entorno preferida: REDIS_CONNECTION.
    /// </summary>
    public string? RedisConnectionString { get; set; }

    /// <summary>
    /// Identidad sintética usada por los tokens service-to-service firmados con
    /// la misma clave JWT (p. ej. ms-delivery → ms-commercial). No existe como
    /// usuario en auth, por eso la introspección la excluye de la comprobación
    /// de usuario activo, pero sólo cuando la petición trae el token interno.
    /// </summary>
    public string ServiceSubject { get; set; } =
        "99999999-9999-9999-9999-999999999999";
}
