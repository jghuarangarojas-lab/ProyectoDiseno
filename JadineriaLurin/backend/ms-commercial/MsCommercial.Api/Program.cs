using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using LurinSmart.Persistence;
using MsCommercial.Api.Middleware;
using MsCommercial.Application;
using MsCommercial.Infrastructure;
using MsCommercial.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPlatformSecurity(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ms-commercial API",
        Version = "v1",
        Description = "POS, caja y facturación electrónica SUNAT - Jardinería Lurín Smart"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT emitido por ms-auth."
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

// ---------------------------------------------------------------------------
// JWT emitido por ms-auth. Todos los microservicios comparten issuer,
// audience y clave secreta para validar el mismo token.
// ---------------------------------------------------------------------------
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

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:3000", "http://localhost:5173" };

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

app.UseMiddleware<CommercialExceptionHandlingMiddleware>();
// Debe ir después del middleware de excepciones del servicio: traduce DbException a 503.
app.UseDatabaseFailover();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// El esquema `commercial` y las series SUNAT se aplican en todos los entornos,
// de modo que el contenedor quede operativo contra lurin_smart.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CommercialDbContext>();
    await dbContext.Database.MigrateAsync();
    await CommercialDbContextSeed.SeedAsync(dbContext);
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseInternalServiceAuthentication();
app.UseAuthorization();

app.MapDatabaseFailoverHealth();
app.MapControllers();

// Liveness usado por el readiness del gateway y por el healthcheck de Compose.
app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "ms-commercial" }));

// Endpoint de salud para orquestadores y para validar el enrutamiento del gateway.
app.MapGet("/api/commercial/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ms-commercial",
    timestamp = DateTimeOffset.UtcNow
}));

app.Run();

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ms-auth";
    public string Audience { get; set; } = "jardineria-lurin";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 15;
}
