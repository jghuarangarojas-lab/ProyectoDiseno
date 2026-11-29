using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsDelivery.Application.DTOs;
using MsDelivery.Application.Interfaces;

namespace MsDelivery.Api.Controllers;

/// <summary>Planificación y secuenciación de rutas de despacho.</summary>
[ApiController]
[Route("api/delivery/routes")]
[Produces("application/json")]
public sealed class RoutesController : ControllerBase
{
    private readonly IDispatchService _dispatchService;

    public RoutesController(IDispatchService dispatchService)
    {
        _dispatchService = dispatchService;
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPost]
    [ProducesResponseType<RutaDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRoute(
        [FromBody] CreateRutaDespachoDto request,
        CancellationToken cancellationToken)
    {
        var ruta = await _dispatchService.CreateRutaAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ruta);
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RutaSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoutes(
        [FromQuery] DateOnly? fecha,
        [FromQuery] Guid? repartidorId,
        [FromQuery] string? estado,
        CancellationToken cancellationToken)
    {
        var rutas = await _dispatchService.GetRutasAsync(fecha, repartidorId, estado, cancellationToken);
        return Ok(rutas);
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet("{rutaId:guid}")]
    [ProducesResponseType<RutaDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoute(Guid rutaId, CancellationToken cancellationToken)
    {
        var ruta = await _dispatchService.GetRutaAsync(rutaId, cancellationToken);
        return ruta is null ? NotFound() : Ok(ruta);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPatch("{rutaId:guid}/reorder")]
    [ProducesResponseType<RutaDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReorderStops(
        Guid rutaId,
        [FromBody] ReorderStopsDto request,
        CancellationToken cancellationToken)
    {
        var ruta = await _dispatchService.ReorderStopsAsync(rutaId, request, cancellationToken);
        return Ok(ruta);
    }
}
