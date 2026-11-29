using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using LurinSmart.Persistence;
using MsDelivery.Api.Middleware;
using MsDelivery.Application;
using MsDelivery.Infrastructure;
using MsDelivery.Infrastructure.Persistence;
using MsDelivery.Infrastructure.Storage;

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
        Title = "ms-delivery API",
        Version = "v1",
        Description = "Logística de última milla y comprobantes de entrega de Jardinería Lurín Smart."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese el token JWT con el prefijo Bearer."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = "Bearer"
            }
        }] = Array.Empty<string>()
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

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200", "http://localhost:5173" };

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<DomainExceptionHandlingMiddleware>();
// Debe ir después del middleware de excepciones del servicio: traduce DbException a 503.
app.UseDatabaseFailover();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// El esquema y los datos base se aplican en cualquier entorno (incluido Docker),
// de modo que el contenedor quede operativo contra el esquema delivery de lurin_smart.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
    await dbContext.Database.MigrateAsync();
    await DeliveryDbContextSeed.SeedAsync(dbContext);
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseInternalServiceAuthentication();
app.UseAuthorization();

var fileStorageOptions = app.Configuration
        .GetSection(LocalFileStorageOptions.SectionName)
        .Get<LocalFileStorageOptions>()
    ?? new LocalFileStorageOptions();

var storageRootPath = Path.GetFullPath(fileStorageOptions.RootPath);
Directory.CreateDirectory(storageRootPath);

var filesRequestPath = string.IsNullOrWhiteSpace(fileStorageOptions.BaseUrl)
    ? "/files"
    : $"/{fileStorageOptions.BaseUrl.Trim('/')}";

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storageRootPath),
    RequestPath = filesRequestPath,
    ContentTypeProvider = new FileExtensionContentTypeProvider()
});

// Liveness usado por el readiness del gateway y por el healthcheck de Compose.
app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "ms-delivery" }))
    .WithTags("Health")
    .AllowAnonymous();

app.MapGet("/api/delivery/health", () => Results.Ok(new
    {
        status = "healthy",
        service = "ms-delivery",
        schema = "delivery"
    }))
    .WithTags("Health")
    .AllowAnonymous();

app.MapDatabaseFailoverHealth();
app.MapControllers();

app.Run();

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ms-auth";
    public string Audience { get; set; } = "jardineria-lurin";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 15;
}
