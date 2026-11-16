using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsCommercial.Api.Extensions;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/commercial/sales")]
[Produces("application/json")]
public sealed class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    [HttpPost]
    [ProducesResponseType<VentaDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateVentaPosDto request,
        CancellationToken cancellationToken)
    {
        var venta = await _saleService.CreateAsync(User.GetCajeroId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = venta.Id }, venta);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VentaSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Query(
        [FromQuery] VentaQuery query,
        CancellationToken cancellationToken)
    {
        var ventas = await _saleService.QueryAsync(query, cancellationToken);
        return Ok(ventas);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<VentaDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var venta = await _saleService.GetAsync(id, cancellationToken);
        return Ok(venta);
    }
}
