using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;

namespace MsInventory.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Produces("application/json")]
public sealed class CatalogController : ControllerBase
{
    private readonly IInventoryManagementService _service;

    public CatalogController(IInventoryManagementService service)
    {
        _service = service;
    }

    [HttpGet("catalog")]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<IReadOnlyList<CatalogItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCatalog(
        [FromQuery] string? search,
        [FromQuery] Guid? categoriaId,
        [FromQuery] string? tipo,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetCatalogAsync(search, categoriaId, tipo, cancellationToken));
    }

    [HttpGet("categories")]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<IReadOnlyList<CategoriaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetCategoriasAsync(cancellationToken));
    }

    [HttpPost("categories")]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<CategoriaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoriaDto request, CancellationToken cancellationToken)
    {
        var categoria = await _service.CreateCategoriaAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetCategories), new { id = categoria.Id }, categoria);
    }

    [HttpGet("species")]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<IReadOnlyList<EspecieVegetalDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpecies(
        [FromQuery] string? search,
        [FromQuery] Guid? categoriaId,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetEspeciesAsync(search, categoriaId, cancellationToken));
    }

    [HttpPost("species")]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<EspecieVegetalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSpecies([FromBody] CreateEspecieVegetalDto request, CancellationToken cancellationToken)
    {
        var especie = await _service.CreateEspecieAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, especie);
    }

    [HttpGet("dashboard")]
    [Authorize(Policy = "inventory.read")]
    [ProducesResponseType<InventoryDashboardDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        return Ok(await _service.GetDashboardAsync(cancellationToken));
    }
}
