using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsDelivery.Application.DTOs;
using MsDelivery.Application.Interfaces;

namespace MsDelivery.Api.Controllers;

/// <summary>Administración de la flota de última milla.</summary>
[ApiController]
[Route("api/delivery/vehicles")]
[Produces("application/json")]
public sealed class VehiclesController : ControllerBase
{
    private readonly IDispatchService _dispatchService;

    public VehiclesController(IDispatchService dispatchService)
    {
        _dispatchService = dispatchService;
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VehiculoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVehicles(
        [FromQuery] bool? soloDisponibles,
        CancellationToken cancellationToken)
    {
        var vehiculos = await _dispatchService.GetVehiculosAsync(soloDisponibles, cancellationToken);
        return Ok(vehiculos);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPost]
    [ProducesResponseType<VehiculoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateVehicle(
        [FromBody] CreateVehiculoDto request,
        CancellationToken cancellationToken)
    {
        var vehiculo = await _dispatchService.CreateVehiculoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, vehiculo);
    }
}
