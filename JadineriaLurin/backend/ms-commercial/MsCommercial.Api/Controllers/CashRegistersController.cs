using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsCommercial.Api.Extensions;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/commercial/cash-registers")]
[Produces("application/json")]
public sealed class CashRegistersController : ControllerBase
{
    private readonly ICashRegisterService _cashRegisterService;

    public CashRegistersController(ICashRegisterService cashRegisterService)
    {
        _cashRegisterService = cashRegisterService;
    }

    [HttpGet("current")]
    [ProducesResponseType<CajaTurnoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var caja = await _cashRegisterService.GetCurrentAsync(User.GetCajeroId(), cancellationToken);

        if (caja is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Caja no abierta",
                detail: "El cajero autenticado no tiene un turno de caja abierto.");
        }

        return Ok(caja);
    }

    [HttpPost("open")]
    [ProducesResponseType<CajaTurnoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Open(
        [FromBody] OpenCashRegisterDto request,
        CancellationToken cancellationToken)
    {
        var caja = await _cashRegisterService.OpenAsync(User.GetCajeroId(), request, cancellationToken);
        return Created($"/api/commercial/cash-registers/{caja.Id}", caja);
    }

    [HttpPost("{id:guid}/close")]
    [ProducesResponseType<CajaTurnoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Close(
        Guid id,
        [FromBody] CloseCashRegisterDto request,
        CancellationToken cancellationToken)
    {
        var caja = await _cashRegisterService.CloseAsync(User.GetCajeroId(), id, request, cancellationToken);
        return Ok(caja);
    }
}
