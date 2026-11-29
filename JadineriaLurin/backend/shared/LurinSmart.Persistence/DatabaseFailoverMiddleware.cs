using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LurinSmart.Persistence;

/// <summary>
/// Traduce fallos de conexión con PostgreSQL a 503 sin filtrar detalles del
/// motor, la cadena de conexión ni stack traces al cliente.
/// Se registra DESPUÉS del middleware de excepciones del servicio para que
/// actúe antes de que éste convierta el error en un 500 genérico.
/// </summary>
public sealed class DatabaseFailoverMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DatabaseFailoverMiddleware> _logger;

    public DatabaseFailoverMiddleware(RequestDelegate next, ILogger<DatabaseFailoverMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (IsDatabaseFailure(ex))
        {
            _logger.LogError(ex, "Base de datos no disponible al procesar {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
                return;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "El servicio de datos no está disponible. Reintente la operación.",
                code = "DATABASE_UNAVAILABLE"
            });
        }
    }

    private static bool IsDatabaseFailure(Exception exception) =>
        exception is DbException or NpgsqlException ||
        (exception is DbUpdateException update && update.InnerException is DbException or NpgsqlException);
}

public static class DatabaseFailoverMiddlewareExtensions
{
    public static IApplicationBuilder UseDatabaseFailover(this IApplicationBuilder app) =>
        app.UseMiddleware<DatabaseFailoverMiddleware>();

    /// <summary>Estado observable del failover, útil para el runbook de Docker/Azure.</summary>
    public static IEndpointRouteBuilder MapDatabaseFailoverHealth(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/database", async (DatabaseFailoverState state) =>
        {
            var activa = state.ActiveConnection;
            var conecta = await CanConnectAsync(activa);
            var respuesta = new
            {
                status = conecta ? "ok" : "degraded",
                active = state.IsUsingBackup ? "backup" : "primary",
                usingBackup = state.IsUsingBackup,
                reachable = conecta,
                primaryConfigured = !string.IsNullOrWhiteSpace(state.PrimaryConnection),
                backupConfigured = !string.IsNullOrWhiteSpace(state.BackupConnection),
                timestamp = DateTimeOffset.UtcNow
            };

            return conecta
                ? Results.Ok(respuesta)
                : Results.Json(respuesta, statusCode: StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();

        return endpoints;
    }

    private static async Task<bool> CanConnectAsync(string connectionString)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
