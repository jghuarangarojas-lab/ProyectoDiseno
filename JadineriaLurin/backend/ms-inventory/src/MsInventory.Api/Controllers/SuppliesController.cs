using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;

namespace MsInventory.Api.Controllers;

[ApiController]
[Route("api/inventory/supplies")]
[Produces("application/json")]
public sealed class SuppliesController : ControllerBase
{
    private readonly IInventoryManagementService _service;

    public SuppliesController(IInventoryManagementService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<IReadOnlyList<ProductoInsumoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSupplies(
        [FromQuery] string? tipoInsumo,
        [FromQuery] bool soloBajoStock = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetProductosInsumoAsync(tipoInsumo, soloBajoStock, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<ProductoInsumoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSupply([FromBody] CreateProductoInsumoDto request, CancellationToken cancellationToken)
    {
        var insumo = await _service.CreateProductoInsumoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, insumo);
    }

    [HttpPatch("{id:guid}/restock")]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<ProductoInsumoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restock(Guid id, [FromBody] RestockInsumoDto request, CancellationToken cancellationToken)
    {
        return Ok(await _service.RestockProductoInsumoAsync(id, request, cancellationToken));
    }
}
