using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsServices.Application.DTOs;
using MsServices.Application.Interfaces.Services;
using MsServices.Domain.Enums;

namespace MsServices.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/services")]
[Produces("application/json")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly ICitaService _citas;

    public AppointmentsController(ICitaService citas) => _citas = citas;

    [HttpGet("appointments")]
    [ProducesResponseType<IReadOnlyList<CitaCalendarioDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] DateTime? start,
        [FromQuery] DateTime? end,
        [FromQuery] Guid? jardineroId,
        [FromQuery] string? tipoServicio,
        [FromQuery] string? estadoPago,
        CancellationToken cancellationToken)
    {
        TipoServicioMantenimiento? tipo = null;
        if (!string.IsNullOrWhiteSpace(tipoServicio))
        {
            if (!Enum.TryParse<TipoServicioMantenimiento>(tipoServicio.Trim(), ignoreCase: true, out var value))
                return BadRequest(Problem($"Tipo de servicio inválido: '{tipoServicio}'. Valores: {string.Join(", ", Enum.GetNames<TipoServicioMantenimiento>())}."));

            tipo = value;
        }

        EstadoPagoCita? pago = null;
        if (!string.IsNullOrWhiteSpace(estadoPago))
        {
            if (!Enum.TryParse<EstadoPagoCita>(estadoPago.Trim(), ignoreCase: true, out var value))
                return BadRequest(Problem($"Estado de pago inválido: '{estadoPago}'. Valores: {string.Join(", ", Enum.GetNames<EstadoPagoCita>())}."));

            pago = value;
        }

        var citas = await _citas.ListAsync(start, end, jardineroId, tipo, pago, cancellationToken);
        return Ok(citas);
    }

    [HttpPost("appointments")]
    [ProducesResponseType<CitaCalendarioDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCitaDto dto,
        CancellationToken cancellationToken)
    {
        var cita = await _citas.CreateAsync(dto, cancellationToken);
        return Created($"/api/services/appointments/{cita.Id}", cita);
    }

    [HttpPatch("appointments/{id:guid}/status")]
    [ProducesResponseType<CitaCalendarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateCitaStatusDto dto,
        CancellationToken cancellationToken)
    {
        var cita = await _citas.UpdateStatusAsync(id, dto, cancellationToken);
        return Ok(cita);
    }

    private static ProblemDetails Problem(string detail) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Solicitud inválida",
        Detail = detail
    };
}
