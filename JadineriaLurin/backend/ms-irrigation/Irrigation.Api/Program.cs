using System.Text;
using Irrigation.Api.Hubs;
using Irrigation.Api.Middlewares;
using Irrigation.Api.Realtime;
using Irrigation.Application;
using Irrigation.Application.Interfaces.Realtime;
using Irrigation.Infrastructure;
using Irrigation.Infrastructure.Persistence;
using LurinSmart.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPlatformSecurity(builder.Configuration);
builder.Services.AddSingleton<IrrigationHubNotifier>();
builder.Services.AddSingleton<IIrrigationStateNotifier>(provider =>
    provider.GetRequiredService<IrrigationHubNotifier>());
builder.Services.AddSingleton<IIrrigationRealtimeNotifier>(provider =>
    provider.GetRequiredService<IrrigationHubNotifier>());
builder.Services.AddSignalR();
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ms-irrigation API",
        Version = "v1",
        Description = "Microservicio de riego: comandos MQTT, ciclo de vida de acciones de riego y actualizaciones en tiempo real por SignalR."
    });
});

// Validación del JWT emitido por ms-auth (misma clave compartida en lurin_network).
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("La sección 'Jwt' no está configurada en appsettings.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey))
        };

        // Revocación inmediata contra ms-auth (jti + usuario), no sólo expiración.
        options.UsePlatformTokenValidation();
    });

builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
// Debe ir después del middleware de excepciones del servicio: traduce DbException a 503.
app.UseDatabaseFailover();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("frontend");
app.UseAuthentication();
app.UseInternalServiceAuthentication();
app.UseAuthorization();
app.MapDatabaseFailoverHealth();
// Liveness del clúster YARP y del healthcheck de Compose (sin acceso a BD).
app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "ms-irrigation" }));
app.MapControllers();
app.MapHub<IrrigationHub>("/hubs/irrigation");

await ApplyDatabaseSchemaAsync(app);

app.Run();

static async Task ApplyDatabaseSchemaAsync(WebApplication application)
{
    using var scope = application.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<IrrigationDbContext>();
        await dbContext.Database.MigrateAsync();
        logger.LogInformation("Esquema de la base de datos aplicado correctamente");
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "No se pudo aplicar el esquema de la base de datos");
    }
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ms-auth";
    public string Audience { get; set; } = "jardineria-lurin";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 15;
}
