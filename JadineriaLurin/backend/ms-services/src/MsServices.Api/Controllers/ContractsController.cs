using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.Services;

namespace MsServices.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/services")]
[Produces("application/json")]
public sealed class ContractsController : ControllerBase
{
    private readonly IProyectoService _proyectos;

    public ContractsController(IProyectoService proyectos) => _proyectos = proyectos;

    /// <summary>
    /// Firma digital del contrato. La IP se toma del HttpContext (respetando X-Forwarded-For
    /// del API Gateway) y los claims sub/email se propagan al documento.
    /// </summary>
    [HttpPost("projects/{id:guid}/contract/sign")]
    [ProducesResponseType<ContratoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Sign(
        Guid id,
        [FromBody] SignContractDto dto,
        CancellationToken cancellationToken)
    {
        var ip = ObtenerIpCliente();
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.Identity?.Name;

        var firmadoPor = string.IsNullOrWhiteSpace(email) ? sub : email;
        var contrato = await _proyectos.SignContractAsync(id, dto, ip, firmadoPor, cancellationToken);

        return Ok(contrato);
    }

    private string ObtenerIpCliente()
    {
        var forwarded = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            var first = forwarded.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(first))
                return first;
        }

        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP no disponible";
    }
}
