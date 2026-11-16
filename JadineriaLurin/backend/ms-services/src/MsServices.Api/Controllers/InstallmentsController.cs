using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.Services;

namespace MsServices.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/services")]
[Produces("application/json")]
public sealed class InstallmentsController : ControllerBase
{
    private readonly IProyectoService _proyectos;

    public InstallmentsController(IProyectoService proyectos) => _proyectos = proyectos;

    [HttpPost("projects/{id:guid}/installments")]
    [ProducesResponseType<IReadOnlyList<CuotaPagoDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCustomInstallments(
        Guid id,
        [FromBody] SetCustomInstallmentsDto dto,
        CancellationToken cancellationToken)
    {
        var cuotas = await _proyectos.SetInstallmentsAsync(id, dto, cancellationToken);
        return Created($"/api/services/projects/{id}/installments", cuotas);
    }

    [HttpPatch("installments/{cuotaId:guid}/pay")]
    [ProducesResponseType<CuotaPagoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PayInstallment(Guid cuotaId, CancellationToken cancellationToken)
    {
        var cuota = await _proyectos.PayInstallmentAsync(cuotaId, cancellationToken);
        return Ok(cuota);
    }
}
