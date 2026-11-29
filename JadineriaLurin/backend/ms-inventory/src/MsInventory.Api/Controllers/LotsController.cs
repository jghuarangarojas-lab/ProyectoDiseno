using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;

namespace MsInventory.Api.Controllers;

[ApiController]
[Route("api/inventory/lots")]
[Produces("application/json")]
public sealed class LotsController : ControllerBase
{
    private readonly IInventoryManagementService _service;

    public LotsController(IInventoryManagementService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<IReadOnlyList<LoteCultivoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLots(
        [FromQuery] Guid? especieId,
        [FromQuery] string? estado,
        [FromQuery] string? sector,
        [FromQuery] int? proximosAVencerDias,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetLotesAsync(especieId, estado, sector, proximosAVencerDias, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<LoteCultivoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLot(Guid id, CancellationToken cancellationToken)
    {
        var lotes = await _service.GetLotesAsync(null, null, null, null, cancellationToken);
        var lote = lotes.FirstOrDefault(l => l.Id == id);
        return lote is null ? NotFound() : Ok(lote);
    }

    [HttpPost]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<LoteCultivoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateLot([FromBody] CreateLoteCultivoDto request, CancellationToken cancellationToken)
    {
        var lote = await _service.CreateLoteAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetLot), new { id = lote.Id }, lote);
    }

    [HttpPatch("{id:guid}/status-location")]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<LoteCultivoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusLocation(Guid id, [FromBody] UpdateLoteDto request, CancellationToken cancellationToken)
    {
        return Ok(await _service.UpdateLoteStatusLocationAsync(id, request, cancellationToken));
    }
}
