using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/commercial/catalog")]
[Produces("application/json")]
public sealed class CatalogController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CatalogController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    [ProducesResponseType<CatalogDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] string? search,
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        var catalog = await _catalogService.GetCatalogAsync(search, category, cancellationToken);
        return Ok(catalog);
    }
}
