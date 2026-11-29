using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsCommercial.Api.Extensions;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Api.Controllers;

[ApiController]
[Authorize(Policy = "pos.write")]
[Route("api/commercial/sales")]
[Produces("application/json")]
public sealed class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    /// <summary>
    /// Registra una venta POS. El header <c>Idempotency-Key</c> permite repetir
    /// la llamada (doble clic / timeout) sin descontar stock dos veces.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<VentaDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateVentaPosDto request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var venta = await _saleService.CreateAsync(
            User.GetCajeroId(), request, idempotencyKey, cancellationToken);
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

    /// <summary>
    /// Ventas con entrega logística pendiente. Se valida el permiso aquí porque
    /// la policy de clase es pos.write y este endpoint admite pos.read o pos.write.
    /// </summary>
    [HttpGet("pending-delivery")]
    [Authorize(Policy = "pos.read")]
    [ProducesResponseType<IReadOnlyList<PendingDeliveryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPendingDelivery(CancellationToken cancellationToken)
    {
        if (!PuedeLeerPOS())
            return User.Identity?.IsAuthenticated == true ? Forbid() : Unauthorized();

        return Ok(await _saleService.GetPendingDeliveriesAsync(cancellationToken));
    }

    /// <summary>Reintentos idempotentes de la orden de entrega.</summary>
    [HttpPost("{ventaId:guid}/retry-delivery")]
    [ProducesResponseType<VentaDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RetryDelivery(Guid ventaId, CancellationToken cancellationToken)
    {
        var venta = await _saleService.RetryPendingDeliveryAsync(ventaId, cancellationToken);
        return Ok(venta);
    }

    private bool PuedeLeerPOS() =>
        User.Identity?.IsAuthenticated == true
        && (User.IsInRole("ADMIN")
            || User.HasClaim("permission", "pos.read")
            || User.HasClaim("permission", "pos.write"));
}
