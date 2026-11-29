using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MsCommercial.Application.Exceptions;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Api.Middleware;

public sealed class CommercialExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CommercialExceptionHandlingMiddleware> _logger;

    public CommercialExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<CommercialExceptionHandlingMiddleware> logger)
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
        catch (Exception exception)
        {
            await HandleAsync(context, exception);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title) = exception switch
        {
            VentaNotFoundException => (StatusCodes.Status404NotFound, "Venta no encontrada"),
            ComprobanteNotFoundException => (StatusCodes.Status404NotFound, "Comprobante no encontrado"),
            CajaTurnoNotFoundException => (StatusCodes.Status404NotFound, "Turno de caja no encontrado"),
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),

            IdempotencyConflictException => (StatusCodes.Status409Conflict, "Clave de idempotencia ya utilizada"),
            CajaYaAbiertaException => (StatusCodes.Status409Conflict, "Caja ya abierta"),
            ComprobanteNoReintentableException => (StatusCodes.Status409Conflict, "Reenvío SUNAT no permitido"),

            IntegrationException => (StatusCodes.Status400BadRequest, "Operación rechazada por un servicio externo"),
            CommercialDomainException => (StatusCodes.Status400BadRequest, "Error de negocio"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            InvalidOperationException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),

            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
        };

        if (context.Response.HasStarted)
        {
            _logger.LogError(exception, "La respuesta ya inició; no se puede escribir el error.");
            return;
        }

        if (statusCode == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Excepción no controlada procesando {Path}", context.Request.Path);
        else
            _logger.LogInformation(exception, "Solicitud rechazada en {Path} con {StatusCode}", context.Request.Path, statusCode);

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var payload = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = context.Request.Path
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
