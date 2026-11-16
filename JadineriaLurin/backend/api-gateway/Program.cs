using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// CORS: el frontend se sirve desde http://localhost:3000. Se requiere
// AllowCredentials para que SignalR (WebSockets/SSE) funcione a través del
// gateway. El resto de microservicios también aceptan este origen.
// ---------------------------------------------------------------------------
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? new[] { "http://localhost:3000" };

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()
    .WithExposedHeaders("Content-Disposition")));

// ---------------------------------------------------------------------------
// YARP: las rutas y clústeres se cargan desde appsettings.json
// (appsettings.Docker.json sobrescribe los destinos para la red interna).
// ---------------------------------------------------------------------------
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

// SignalR negocia y luego abre un WebSocket contra el mismo path del hub.
// YARP reenvía el upgrade de protocolo; UseWebSockets garantiza que Kestrel
// tenga habilitada la característica antes del proxy.
app.UseWebSockets();
app.UseCors("Frontend");

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "api-gateway",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapReverseProxy();

app.Run();
