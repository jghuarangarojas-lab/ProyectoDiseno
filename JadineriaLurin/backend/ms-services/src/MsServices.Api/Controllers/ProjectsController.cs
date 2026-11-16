using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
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
public sealed class ProjectsController : ControllerBase
{
    private const long MaxUploadBytes = 30 * 1024 * 1024;

    private readonly IProyectoService _proyectos;

    public ProjectsController(IProyectoService proyectos) => _proyectos = proyectos;

    [HttpGet("projects")]
    [ProducesResponseType<IReadOnlyList<ProyectoSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] string? estado,
        [FromQuery] Guid? clienteId,
        CancellationToken cancellationToken)
    {
        EstadoProyectoEnum? parsed = null;
        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse<EstadoProyectoEnum>(estado.Trim(), ignoreCase: true, out var value))
                return BadRequest(Problem($"Estado de proyecto inválido: '{estado}'. Valores: {string.Join(", ", Enum.GetNames<EstadoProyectoEnum>())}."));

            parsed = value;
        }

        var proyectos = await _proyectos.ListAsync(parsed, clienteId, cancellationToken);
        return Ok(proyectos);
    }

    [HttpGet("projects/{id:guid}")]
    [ProducesResponseType<ProyectoDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var proyecto = await _proyectos.GetByIdAsync(id, cancellationToken);
        return Ok(proyecto);
    }

    [HttpPost("projects")]
    [ProducesResponseType<ProyectoDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProyectoDto dto,
        CancellationToken cancellationToken)
    {
        var proyecto = await _proyectos.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = proyecto.Id }, proyecto);
    }

    [HttpPatch("projects/{id:guid}/proposal")]
    [ProducesResponseType<ProyectoDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProposal(
        Guid id,
        [FromBody] UpdateProposalDto dto,
        CancellationToken cancellationToken)
    {
        var proyecto = await _proyectos.UpdateProposalAsync(id, dto, cancellationToken);
        return Ok(proyecto);
    }

    [HttpPost("projects/{id:guid}/approve-design")]
    [ProducesResponseType<ProyectoDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveDesign(
        Guid id,
        [FromBody] ApproveDesignDto dto,
        CancellationToken cancellationToken)
    {
        var proyecto = await _proyectos.ApproveDesignAsync(id, dto, cancellationToken);
        return Ok(proyecto);
    }

    [HttpPost("projects/{id:guid}/files")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType<ArchivoTecnicoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadFile(
        Guid id,
        [FromForm] IFormFile file,
        [FromForm] TipoArchivo tipoArchivo,
        [FromForm] string version,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(Problem("Debe adjuntar un archivo en el campo 'file'."));

        if (file.Length > MaxUploadBytes)
            return BadRequest(Problem("El archivo supera el máximo de 30 MB."));

        await using var stream = file.OpenReadStream();
        var archivo = await _proyectos.AddFileAsync(
            id,
            tipoArchivo,
            version,
            stream,
            file.FileName,
            cancellationToken);

        return Created($"/api/services/projects/{id}/files/{archivo.Id}", archivo);
    }

    [HttpGet("projects/{id:guid}/files")]
    [ProducesResponseType<IReadOnlyList<ArchivoTecnicoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListFiles(Guid id, CancellationToken cancellationToken)
    {
        var archivos = await _proyectos.ListFilesAsync(id, cancellationToken);
        return Ok(archivos);
    }

    [HttpGet("projects/{id:guid}/contract/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContractPdf(Guid id, CancellationToken cancellationToken)
    {
        var file = await _proyectos.GetContractPdfAsync(id, cancellationToken);
        return File(file.Content, "application/pdf", file.FileName);
    }

    private static ProblemDetails Problem(string detail) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Solicitud inválida",
        Detail = detail
    };
}
