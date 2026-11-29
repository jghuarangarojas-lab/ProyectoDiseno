using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// CORS: el frontend se sirve desde http://localhost:3000. Se requiere
// AllowCredentials para que SignalR (WebSockets/SSE) funcione a través del
// gateway. El resto de microservicios también aceptan este origen.
// ---------------------------------------------------------------------------
var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

var envOrigins = (builder.Configuration["ALLOWED_ORIGINS"] ?? string.Empty)
    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

var allowedOrigins = configuredOrigins
    .Concat(envOrigins)
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Length == 0)
{
    allowedOrigins = new[] { "http://localhost:3000" };
}

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()
    .WithExposedHeaders("Content-Disposition")));

// ---------------------------------------------------------------------------
// Rate limiting: protección básica ante saturación/abuso. Se excluye /health
// para que los probes de orquestación no sean limitados.
// ---------------------------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "10";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "too_many_requests",
            message = "Se excedió el límite de solicitudes. Intente nuevamente en unos segundos."
        }, cancellationToken: token);
    };

    options.AddPolicy("fixed", httpContext =>
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("auth-strict", httpContext =>
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter($"auth:{partitionKey}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
});

// ---------------------------------------------------------------------------
// YARP: las rutas y clústeres se cargan desde appsettings.json
// (appsettings.Docker.json sobrescribe los destinos para la red interna).
// ---------------------------------------------------------------------------
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// readiness real: cada clúster debe responder /health/live antes de recibir tráfico.
var healthChecks = builder.Services.AddHealthChecks();
foreach (var cluster in builder.Configuration.GetSection("ReverseProxy:Clusters").GetChildren())
{
    var address = cluster.GetSection("Destinations:primary:Address").Value;
    if (string.IsNullOrWhiteSpace(address) || !Uri.TryCreate(address, UriKind.Absolute, out var baseUri))
    {
        continue;
    }

    var healthUri = new Uri(baseUri, "health/live");
    healthChecks.AddAsyncCheck(
        name: $"cluster-{cluster.Key}",
        check: async cancellationToken =>
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            try
            {
                using var response = await client.GetAsync(healthUri, cancellationToken);
                return response.IsSuccessStatusCode
                    ? HealthCheckResult.Healthy($"{cluster.Key}: {response.StatusCode}")
                    : HealthCheckResult.Unhealthy($"{cluster.Key}: {response.StatusCode}");
            }
            catch (Exception exception)
            {
                return HealthCheckResult.Unhealthy($"{cluster.Key}: {exception.Message}");
            }
        },
        tags: ["ready"]);
}

// Solo se confía en X-Forwarded-* cuando se declaran proxies de confianza.
// Sin reverse proxy, RemoteIpAddress es la fuente real para el rate limiting.
var trustedProxyValues = (builder.Configuration["TRUSTED_PROXY_IPS"] ?? string.Empty)
    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();

    if (trustedProxyValues.Length == 0)
    {
        options.ForwardedHeaders = ForwardedHeaders.None;
        return;
    }

    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var value in trustedProxyValues)
    {
        var parts = value.Split('/');
        if (parts.Length == 2 &&
            IPAddress.TryParse(parts[0], out var networkAddress) &&
            int.TryParse(parts[1], out var prefixLength))
        {
            options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(networkAddress, prefixLength));
        }
        else if (IPAddress.TryParse(value, out var address))
        {
            options.KnownProxies.Add(address);
        }
    }
});

var app = builder.Build();

app.UseForwardedHeaders();

// SignalR negocia y luego abre un WebSocket contra el mismo path del hub.
// YARP reenvía el upgrade de protocolo; UseWebSockets garantiza que Kestrel
// tenga habilitada la característica antes del proxy.
app.UseWebSockets();
app.UseCors("Frontend");
app.UseRateLimiter();

// El token de servicio es secreto y sólo debe circular en la red interna:
// un cliente del gateway nunca puede inyectar identidad ADMIN con él.
app.Use(async (context, next) =>
{
    context.Request.Headers.Remove("X-Internal-Service-Token");
    await next(context);
});

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "api-gateway",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "api-gateway" }));
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapReverseProxy();

app.Run();
