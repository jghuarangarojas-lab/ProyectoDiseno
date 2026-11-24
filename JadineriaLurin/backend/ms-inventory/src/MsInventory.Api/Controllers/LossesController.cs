using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsInventory.Api.Models;
using MsInventory.Application.DTOs;
using MsInventory.Application.Interfaces;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/inventory/losses")]
[Produces("application/json")]
public sealed class LossesController : ControllerBase
{
    private const long MaxEvidencePhotoBytes = 10 * 1024 * 1024;

    private readonly IInventoryManagementService _service;

    public LossesController(IInventoryManagementService service)
    {
        _service = service;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxEvidencePhotoBytes)]
    [ProducesResponseType<RegistroMermaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterLoss([FromForm] CreateRegistroMermaForm form, CancellationToken cancellationToken)
    {
        if (form.EvidenciaFoto is null || form.EvidenciaFoto.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Fotografía obligatoria",
                Detail = "La trazabilidad fitosanitaria exige adjuntar una fotografía de respaldo (máx. 10 MB)."
            });
        }

        if (form.EvidenciaFoto.Length > MaxEvidencePhotoBytes)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Fotografía demasiado grande",
                Detail = "La evidencia no puede superar los 10 MB."
            });
        }

        await using var photoStream = new MemoryStream();
        await form.EvidenciaFoto.CopyToAsync(photoStream, cancellationToken);
        photoStream.Position = 0;

        var registro = await _service.CreateRegistroMermaAsync(new CreateRegistroMermaCommand
        {
            LoteId = form.LoteId,
            CantidadAfectada = form.CantidadAfectada,
            Causa = form.Causa,
            Observaciones = form.Observaciones,
            EvidenciaFotoStream = photoStream,
            EvidenciaFotoFileName = form.EvidenciaFoto.FileName,
            RegistradoPorUserId = GetCurrentUserId()
        }, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, registro);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RegistroMermaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLosses(
        [FromQuery] Guid? loteId,
        [FromQuery] string? causa,
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetRegistrosMermaAsync(loteId, causa, fechaInicio, fechaFin, cancellationToken));
    }

    /// <summary>sub de ms-auth se mapea a NameIdentifier cuando MapInboundClaims=true.</summary>
    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var userId))
            throw new DomainException("No se pudo identificar al responsable desde el token JWT (claim 'sub').");

        return userId;
    }
}
