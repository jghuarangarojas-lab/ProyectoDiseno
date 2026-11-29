using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Api.Controllers;

/// <summary>
/// Integración síncrona con POS. Acepta el contrato batch nuevo y el contrato
/// legacy (productId/quantity) usado hoy por ms-commercial en la red interna.
/// </summary>
[ApiController]
[Route("api/inventory/stock")]
[Produces("application/json")]
public sealed class StockController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IInventoryManagementService _managementService;
    private readonly IInventoryService _legacyService;

    public StockController(IInventoryManagementService managementService, IInventoryService legacyService)
    {
        _managementService = managementService;
        _legacyService = legacyService;
    }

    [HttpPost("deduct")]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<StockBatchResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<DeductStockResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deduct([FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        if (body.ValueKind != JsonValueKind.Object)
            throw new DomainException("El cuerpo de la petición debe ser un objeto JSON.");

        // Contrato anterior: { productId, quantity, reason }.
        if (body.TryGetProperty("productId", out _))
        {
            var legacy = body.Deserialize<LegacyDeductStockRequest>(JsonOptions)
                ?? throw new DomainException("No se pudo interpretar la solicitud de descuento.");

            var result = await _legacyService.DeductStockForSaleAsync(
                new DeductStockRequest(
                    legacy.ProductId,
                    legacy.Quantity,
                    legacy.Reason,
                    legacy.ConcurrencyToken),
                cancellationToken);

            return Ok(new
            {
                productId = result.ProductId,
                sku = result.Sku,
                commonName = result.CommonName,
                stockAvailable = result.StockAvailable,
                stockMinimum = result.StockMinimum,
                alertTriggered = result.LowStockAlertTriggered,
                concurrencyToken = result.ConcurrencyToken
            });
        }

        var batch = body.Deserialize<DeductStockBatchDto>(JsonOptions)
            ?? throw new DomainException("No se pudo interpretar la solicitud de descuento por lote.");

        return Ok(await _managementService.DeductStockBatchAsync(batch, cancellationToken));
    }

    [HttpPost("release")]
    [Authorize(Policy = "inventory.write")]
    [ProducesResponseType<StockBatchResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Release([FromBody] ReleaseStockBatchDto request, CancellationToken cancellationToken)
    {
        return Ok(await _managementService.ReleaseStockBatchAsync(request, cancellationToken));
    }
}
