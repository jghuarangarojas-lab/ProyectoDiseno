using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MsDelivery.Domain.Enums;
using MsDelivery.Domain.Exceptions;

namespace MsDelivery.Api.Middleware;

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
        var (statusCode, title) = exception switch
        {
            DeliveryOrderNotFoundException => (StatusCodes.Status404NotFound, "Orden de entrega no encontrada"),
            DriverNotFoundException => (StatusCodes.Status404NotFound, "Repartidor no encontrado"),
            VehiculoNotFoundException => (StatusCodes.Status404NotFound, "Vehículo no encontrado"),
            RutaDespachoNotFoundException => (StatusCodes.Status404NotFound, "Ruta de despacho no encontrada"),
            OrdenDespachoNotFoundException => (StatusCodes.Status404NotFound, "Orden de despacho no encontrada"),
            CapacidadExcedidaException => (StatusCodes.Status400BadRequest, "Capacidad del vehículo excedida"),
            PruebaEntregaIncompletaException => (StatusCodes.Status400BadRequest, "Prueba de entrega incompleta"),
            CoordenadasInvalidasException => (StatusCodes.Status400BadRequest, "Coordenadas GPS inválidas"),
            InvalidStatusTransitionException => (StatusCodes.Status409Conflict, "Transición de estado no permitida"),
            EstadoOrdenInvalidoException => (StatusCodes.Status409Conflict, "Estado de orden inválido para la operación"),
            ConflictoDominioException => (StatusCodes.Status409Conflict, "Conflicto con el estado actual del negocio"),
            ProofOfDeliveryMissingException => (StatusCodes.Status400BadRequest, "Prueba de entrega requerida"),
            DomainException => (StatusCodes.Status400BadRequest, "Error de negocio"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Conflicto con el estado actual del recurso"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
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
            Detail = exception.Message,
            Instance = context.Request.Path
        };

        switch (exception)
        {
            case VehiculoNotFoundException ex:
                payload.Extensions["vehiculoId"] = ex.Id;
                break;
            case RutaDespachoNotFoundException ex:
                payload.Extensions["rutaId"] = ex.Id;
                break;
            case OrdenDespachoNotFoundException ex:
                payload.Extensions["ordenId"] = ex.Id;
                break;
            case CapacidadExcedidaException ex:
                payload.Extensions["placa"] = ex.Placa;
                payload.Extensions["excesoPesoKg"] = ex.ExcesoPesoKg;
                payload.Extensions["excesoVolumenM3"] = ex.ExcesoVolumenM3;
                break;
            case EstadoOrdenInvalidoException ex:
                payload.Extensions["estadoActual"] = ex.EstadoActual.ToCode();
                payload.Extensions["estadoEsperado"] = ex.EstadoEsperado.ToCode();
                break;
        }

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
