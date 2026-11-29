using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Auth.Api.Middleware;
using Auth.Application;
using Auth.Application.Common.Interfaces;
using Auth.Application.Common.Models;
using Auth.Infrastructure;
using Auth.Infrastructure.Persistence;
using LurinSmart.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Capas de Clean Architecture
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ms-auth valida la revocación contra su propia BD; aquí sólo necesita la
// configuración del token interno usado por la introspección de los 6 servicios.
builder.Services.Configure<PlatformSecurityOptions>(
    builder.Configuration.GetSection(PlatformSecurityOptions.SectionName));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ms-auth API",
        Version = "v1",
        Description = "Microservicio de autenticación y recuperación de contraseñas - Jardinería Lurín"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese el token JWT sin el prefijo 'Bearer'. Ejemplo: {token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ---------------------------------------------------------------
// Autenticación JWT Bearer
// ---------------------------------------------------------------
var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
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
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
        };

        // Resiliencia/seguridad: invalida tokens revocados o de usuarios desactivados.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var dbContext = context.HttpContext.RequestServices.GetRequiredService<AuthDbContext>();
                var jti = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value
                          ?? context.Principal?.FindFirst("jti")?.Value;
                var subject = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
                              ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var revocationCache = context.HttpContext.RequestServices.GetRequiredService<IRevocationCache>();
                if (!string.IsNullOrWhiteSpace(jti) && revocationCache.IsRevoked(jti))
                {
                    context.HttpContext.Items[PlatformJwtValidationExtensions.RevokedItemKey] = true;
                    context.Fail("La sesión fue revocada.");
                    return;
                }

                if (!string.IsNullOrWhiteSpace(jti))
                {
                    var revoked = await dbContext.SesionesAuditoria
                        .AsNoTracking()
                        .AnyAsync(s => s.TokenJwtId == jti && s.Revocado, context.HttpContext.RequestAborted);

                    if (revoked)
                    {
                        var expClaim = context.Principal?.FindFirst("exp")?.Value;
                        var expiresAt = long.TryParse(expClaim, out var expUnix)
                            ? DateTimeOffset.FromUnixTimeSeconds(expUnix)
                            : DateTimeOffset.UtcNow.AddHours(1);
                        revocationCache.MarkRevoked(jti, expiresAt);
                        context.HttpContext.Items[PlatformJwtValidationExtensions.RevokedItemKey] = true;
                        context.Fail("La sesión fue revocada.");
                        return;
                    }
                }

                if (Guid.TryParse(subject, out var publicId))
                {
                    var user = await dbContext.Users
                        .AsNoTracking()
                        .Select(u => new { u.PublicId, u.IsActive, u.Estado })
                        .FirstOrDefaultAsync(u => u.PublicId == publicId, context.HttpContext.RequestAborted);

                    if (user is null || !user.IsActive || user.Estado != Auth.Domain.Enums.UsuarioEstado.Activo)
                    {
                        context.HttpContext.Items[PlatformJwtValidationExtensions.RevokedItemKey] = true;
                        context.Fail("El usuario no está activo o no existe.");
                    }
                }
            },

            OnChallenge = context =>
            {
                // Revocado = 403; token ausente/expirado = 401.
                if (context.HttpContext.Items.ContainsKey(PlatformJwtValidationExtensions.RevokedItemKey))
                {
                    // Sin HandleResponse el JwtBearerHandler continúa el challenge y
                    // sobrescribe el 403 con un 401, incluso si el cuerpo ya se escribió.
                    context.HandleResponse();
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    return context.Response.WriteAsJsonAsync(new
                    {
                        error = "La sesión fue revocada. Inicie sesión nuevamente.",
                        code = "TOKEN_REVOKED"
                    });
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyHeader().AllowAnyMethod();

        if (allowedOrigins is { Length: > 0 })
        {
            policy.WithOrigins(allowedOrigins);
        }
        else
        {
            policy.AllowAnyOrigin();
        }
    });
});

var app = builder.Build();

// Inicialización de la base de datos (esquema + roles base)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await dbContext.Database.MigrateAsync();
    await DbInitializer.SeedAsync(dbContext);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
// Debe ir después del middleware de excepciones del servicio: traduce DbException a 503.
app.UseDatabaseFailover();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseInternalServiceAuthentication();
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "ms-auth" }));
app.MapGet("/api/auth/health", async (AuthDbContext dbContext, CancellationToken cancellationToken) =>
{
    try
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        var payload = new
        {
            status = canConnect ? "healthy" : "degraded",
            service = "ms-auth",
            database = canConnect ? "up" : "down",
            timestamp = DateTimeOffset.UtcNow
        };

        return canConnect ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            status = "unhealthy",
            service = "ms-auth",
            database = "down",
            error = ex.GetType().Name,
            timestamp = DateTimeOffset.UtcNow
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapDatabaseFailoverHealth();
app.MapControllers();

app.Run();
