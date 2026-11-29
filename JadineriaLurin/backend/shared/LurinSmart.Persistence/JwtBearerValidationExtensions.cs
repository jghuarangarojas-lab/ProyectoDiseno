using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LurinSmart.Persistence;

public static class PlatformPolicyNames
{
    public const string PosRead = "pos.read";
    public const string PosWrite = "pos.write";
    public const string InventoryRead = "inventory.read";
    public const string InventoryWrite = "inventory.write";
    public const string IotRead = "iot.read";
    public const string IotWrite = "iot.write";
    public const string IrrigationRead = "irrigation.read";
    public const string IrrigationWrite = "irrigation.write";
    public const string ServicesRead = "services.read";
    public const string ServicesWrite = "services.write";
    public const string DeliveryRead = "delivery.read";
    public const string DeliveryWrite = "delivery.write";
    public const string AuthRead = "auth.read";
    public const string AuthWrite = "auth.write";

    public static readonly string[] All =
    {
        PosRead, PosWrite, InventoryRead, InventoryWrite, IotRead, IotWrite,
        IrrigationRead, IrrigationWrite, ServicesRead, ServicesWrite,
        DeliveryRead, DeliveryWrite, AuthRead, AuthWrite
    };
}

public static class PlatformJwtValidationExtensions
{
    public const string RevokedItemKey = "platform_token_revoked";

    /// <summary>
    /// Registra introspección de tokens, policies por permiso y el HttpClient
    /// interno hacia ms-auth. Los 6 servicios restantes usan esta misma
    /// configuración para que una revocación se aplique de inmediato en toda
    /// la plataforma, sin depender de la expiración del JWT.
    /// </summary>
    public static IServiceCollection AddPlatformSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<PlatformSecurityOptions>(
            configuration.GetSection(PlatformSecurityOptions.SectionName));

        var options = configuration.GetSection(PlatformSecurityOptions.SectionName)
                          .Get<PlatformSecurityOptions>()
                      ?? new PlatformSecurityOptions();

        ValidateRequiredSecrets(configuration, options.ServiceToken);

        var baseUrl = string.IsNullOrWhiteSpace(options.AuthBaseUrl)
            ? "http://ms-auth:8001/"
            : options.AuthBaseUrl.TrimEnd('/') + "/";

        services.AddHttpClient(TokenRevocationValidator.HttpClientName, client =>
        {
            client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromMilliseconds(
                Math.Max(200, options.TimeoutMilliseconds));
        });

        services.AddRedisRevocationStore(configuration);
        services.AddSingleton<ITokenRevocationValidator, TokenRevocationValidator>();

        services.AddAuthorization(auth =>
        {
            foreach (var permission in PlatformPolicyNames.All)
            {
                var required = permission;
                auth.AddPolicy(required, policy => policy.RequireAssertion(context =>
                    context.User.Identity?.IsAuthenticated == true &&
                    (context.User.IsInRole("ADMIN") ||
                     context.User.HasClaim("permission", required))));
            }
        });

        return services;
    }

    /// <summary>
    /// Registra la caché distribuida de revocación. MS-auth la usa para escribir;
    /// el resto de servicios la usa para consultar antes de la introspección.
    /// </summary>
    public static IServiceCollection AddRedisRevocationStore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<PlatformSecurityOptions>(
            configuration.GetSection(PlatformSecurityOptions.SectionName));
        services.AddSingleton<IRedisRevocationStore, RedisRevocationStore>();
        return services;
    }

    /// <summary>Conecta el validador de revocación al middleware JWT Bearer.</summary>
    public static void UsePlatformTokenValidation(this JwtBearerOptions options)
    {
        options.Events = new PlatformJwtBearerEvents();
    }

    /// <summary>
    /// En producción, arrancar con secretos de ejemplo es un error de configuración:
    /// permitiría firmar tokens con una clave pública o suplantar servicios internos.
    /// </summary>
    private static void ValidateRequiredSecrets(IConfiguration configuration, string serviceToken)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                           ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                           ?? "Production";

        if (!string.Equals(environment, "Production", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var jwtSecret = configuration["Jwt:SecretKey"] ?? string.Empty;
        if (EsSecretoDeEjemplo(jwtSecret) || jwtSecret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey debe ser una clave secreta de al menos 32 caracteres (variable JWT_SECRET_KEY).");
        }

        if (EsSecretoDeEjemplo(serviceToken) || serviceToken.Length < 32)
        {
            throw new InvalidOperationException(
                "PlatformSecurity:ServiceToken debe ser un valor secreto de al menos 32 caracteres (variable INTERNAL_SERVICE_TOKEN).");
        }
    }

    private static bool EsSecretoDeEjemplo(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        return value.Contains("DEV_", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("CAMBIAR", StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class PlatformJwtBearerEvents : JwtBearerEvents
{
    public override async Task TokenValidated(TokenValidatedContext context)
    {
        var validator = context.HttpContext.RequestServices
            .GetRequiredService<ITokenRevocationValidator>();

        var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value
                  ?? context.Principal?.FindFirst("jti")?.Value;

        var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                      ?? context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        var result = await validator.ValidateAsync(
            jti ?? string.Empty,
            subject,
            context.HttpContext.RequestAborted);

        if (result.IsRevoked)
        {
            context.HttpContext.Items[PlatformJwtValidationExtensions.RevokedItemKey] = true;
            context.Fail(result.Reason ?? "La sesión fue revocada.");
            return;
        }

        await base.TokenValidated(context);
    }

    public override Task Challenge(JwtBearerChallengeContext context)
    {
        // Un token revocado es un usuario autenticado cuya sesión fue anulada:
        // se devuelve 403 para distinguirlo de un token ausente/expirado (401).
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

        return base.Challenge(context);
    }
}
