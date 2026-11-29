using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LurinSmart.Persistence;

public sealed class TokenRevocationValidator : ITokenRevocationValidator
{
    internal const string HttpClientName = "platform-token-introspection";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly PlatformSecurityOptions _options;
    private readonly ILogger<TokenRevocationValidator> _logger;
    private readonly IRedisRevocationStore _revocationStore;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _revoked = new();

    public TokenRevocationValidator(
        IHttpClientFactory httpClientFactory,
        IOptions<PlatformSecurityOptions> options,
        ILogger<TokenRevocationValidator> logger,
        IRedisRevocationStore revocationStore)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
        _revocationStore = revocationStore;
    }

    public async Task<TokenRevocationResult> ValidateAsync(
        string jti,
        string? subject,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return TokenRevocationResult.Revoked("El token no incluye identificador de sesión (jti).");
        }

        // Redis comparte la revocación entre réplicas. Un fallo de Redis degrada
        // a la introspección (que mantiene FailClosed), nunca aprueba el token.
        if (await _revocationStore.IsRevokedAsync(jti, cancellationToken))
        {
            return TokenRevocationResult.Revoked("La sesión fue revocada.");
        }

        // Sólo se cachean decisiones negativas. Cachear tokens válidos retrasaría
        // una revocación recién registrada en ms-auth.
        if (_revoked.TryGetValue(jti, out var cachedUntil))
        {
            if (cachedUntil > DateTimeOffset.UtcNow)
                return TokenRevocationResult.Revoked("La sesión fue revocada.");

            _revoked.TryRemove(jti, out _);
        }

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(Math.Max(200, _options.TimeoutMilliseconds)));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, timeout.Token);

        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/token/introspect")
            {
                Content = JsonContent.Create(new { jti, subject })
            };
            request.Headers.TryAddWithoutValidation("X-Internal-Service-Token", _options.ServiceToken);

            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                linked.Token);

            if (!response.IsSuccessStatusCode)
            {
                return FailClosed(
                    $"ms-auth rechazó la introspección ({(int)response.StatusCode}).");
            }

            var payload = await response.Content.ReadFromJsonAsync<IntrospectionResponse>(linked.Token);
            if (payload is null)
            {
                return FailClosed("ms-auth devolvió una respuesta de introspección vacía.");
            }

            if (payload.Active)
                return TokenRevocationResult.Valid;

            var reason = string.IsNullOrWhiteSpace(payload.Reason)
                ? "La sesión fue revocada."
                : payload.Reason;

            _revoked[jti] = DateTimeOffset.UtcNow.AddMinutes(
                Math.Max(1, _options.RevokedCacheTtlMinutes));

            return TokenRevocationResult.Revoked(reason);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return FailClosed("ms-auth no respondió a tiempo durante la introspección del token.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "No se pudo consultar la vigencia del token en ms-auth.");
            return FailClosed("No se pudo verificar la vigencia de la sesión.");
        }
    }

    private TokenRevocationResult FailClosed(string reason)
    {
        if (!_options.FailClosed)
        {
            _logger.LogWarning("Introspección no disponible; FailClosed=false, se permite el token. Motivo: {Reason}", reason);
            return TokenRevocationResult.Valid;
        }

        _logger.LogWarning("Introspección no disponible; FailClosed=true. Motivo: {Reason}", reason);
        return TokenRevocationResult.Revoked(reason);
    }

    private sealed class IntrospectionResponse
    {
        public bool Active { get; set; }
        public string? Reason { get; set; }
    }
}
