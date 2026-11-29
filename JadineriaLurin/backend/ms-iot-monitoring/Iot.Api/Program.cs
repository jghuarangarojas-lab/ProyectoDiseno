using System.Text;
using Iot.Api.Hubs;
using Iot.Api.Middlewares;
using Iot.Api.Realtime;
using Iot.Application;
using Iot.Application.Interfaces.Realtime;
using Iot.Infrastructure;
using Iot.Infrastructure.Persistence;
using LurinSmart.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPlatformSecurity(builder.Configuration);
builder.Services.AddSingleton<IotHubNotifier>();
builder.Services.AddSingleton<IIotStateNotifier>(provider => provider.GetRequiredService<IotHubNotifier>());
builder.Services.AddSingleton<IIotRealtimeNotifier>(provider => provider.GetRequiredService<IotHubNotifier>());
builder.Services.AddSignalR();
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ms-iot API",
        Version = "v1",
        Description = "Microservicio IoT: telemetría de sensores, umbrales botánicos, alertas de hardware, " +
                      "reubicación de sensores y actualizaciones en tiempo real por SignalR."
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
app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "ms-iot" }));
app.MapControllers();
app.MapHub<IotHub>("/hubs/iot");

await ApplyDatabaseSchemaAsync(app);

app.Run();

static async Task ApplyDatabaseSchemaAsync(WebApplication application)
{
    using var scope = application.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var environment = application.Environment;
    var configuration = application.Configuration;

    var retryCount = configuration.GetValue<int?>("Database:MigrationRetryCount") ?? 3;
    var retryDelaySeconds = configuration.GetValue<int?>("Database:MigrationRetryDelaySeconds") ?? 5;
    var failFast = configuration.GetValue<bool?>("Database:MigrationFailFast") ?? !environment.IsDevelopment();

    for (var attempt = 1; attempt <= retryCount; attempt++)
    {
        try
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IotDbContext>();
            await dbContext.Database.MigrateAsync();
            logger.LogInformation("Esquema de la base de datos aplicado correctamente");
            return;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "No se pudo aplicar el esquema de la base de datos (intento {Attempt}/{RetryCount})", attempt, retryCount);

            if (attempt == retryCount)
            {
                if (failFast)
                {
                    logger.LogCritical("Fallo al aplicar migraciones. Abortando arranque por política de resiliencia (MigrationFailFast=true).");
                    throw;
                }

                logger.LogWarning("Fallo al aplicar migraciones tras {RetryCount} intentos. Continuando el arranque en modo no controlado. Verifique la conexión a la base de datos.", retryCount);
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds));
        }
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
