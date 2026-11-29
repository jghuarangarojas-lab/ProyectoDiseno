using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using LurinSmart.Persistence;
using MsInventory.Api.Middleware;
using MsInventory.Application;
using MsInventory.Infrastructure;
using MsInventory.Infrastructure.Hubs;
using MsInventory.Infrastructure.Persistence;
using MsInventory.Infrastructure.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPlatformSecurity(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Los enumeradores del catálogo físico viajan como texto legible en el contrato.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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
    ?? new[] { "http://localhost:3000" };

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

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
// de modo que el contenedor quede operativo contra el esquema inventory de lurin_smart.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await dbContext.Database.MigrateAsync();
    await InventoryDbContextSeed.SeedAsync(dbContext);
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

var evidenceRequestPath = string.IsNullOrWhiteSpace(fileStorageOptions.BaseUrl)
    ? "/evidence"
    : $"/{fileStorageOptions.BaseUrl.Trim('/')}";

var contentTypeProvider = new FileExtensionContentTypeProvider();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storageRootPath),
    RequestPath = evidenceRequestPath,
    ContentTypeProvider = contentTypeProvider
});

app.MapDatabaseFailoverHealth();
// Liveness uniforme: el healthcheck de /health/ready del gateway sondea esta ruta
// en los siete clústeres YARP. No consulta BD para no degradar por contingencia.
app.MapGet("/health/live", () => Results.Ok(new { status = "live", service = "ms-inventory" }));
app.MapControllers();
app.MapHub<InventoryHub>("/hubs/inventory");

app.Run();

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ms-auth";
    public string Audience { get; set; } = "jardineria-lurin";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 15;
}
