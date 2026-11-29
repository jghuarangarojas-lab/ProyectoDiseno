using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Api.Middleware;

public sealed class DomainExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DomainExceptionHandlingMiddleware> _logger;

    public DomainExceptionHandlingMiddleware(RequestDelegate next, ILogger<DomainExceptionHandlingMiddleware> logger)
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
        var (statusCode, title, detail) = exception switch
        {
            ProductNotFoundException => (StatusCodes.Status404NotFound, "Producto no encontrado", exception.Message),
            InventoryEntityNotFoundException => (StatusCodes.Status404NotFound, "Recurso no encontrado", exception.Message),
            InsufficientStockException => (StatusCodes.Status409Conflict, "Stock insuficiente", exception.Message),
            // RequestSizeLimit lanza 413 antes del controller; lo convertimos en
            // 400 con mensaje claro para los archivos demasiado grandes.
            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Solicitud inválida o demasiado grande",
                "La solicitud excede el tamaño permitido o el cuerpo no es válido."),
            DomainException => (StatusCodes.Status400BadRequest, "Error de negocio", exception.Message),
            InvalidOperationException => (StatusCodes.Status400BadRequest, "Solicitud inválida", exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor", exception.Message)
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Excepción no controlada procesando {Path}", context.Request.Path);
        }
        else
        {
            _logger.LogInformation(exception, "Rechazada solicitud en {Path} con {StatusCode}", context.Request.Path, statusCode);
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var payload = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
