using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.Services;

namespace MsServices.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/services")]
[Produces("application/json")]
public sealed class CatalogController : ControllerBase
{
    private readonly IServicioCatalogoService _catalogo;

    public CatalogController(IServicioCatalogoService catalogo) => _catalogo = catalogo;

    /// <summary>Catálogo de servicios disponibles para solicitar.</summary>
    [HttpGet("catalog")]
    [ProducesResponseType<IReadOnlyList<ServicioCatalogoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var servicios = await _catalogo.ListAsync(cancellationToken);
        return Ok(servicios);
    }
}
