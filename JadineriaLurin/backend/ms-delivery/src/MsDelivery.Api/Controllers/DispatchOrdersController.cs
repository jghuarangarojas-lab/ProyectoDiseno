using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MsDelivery.Application.DTOs;
using MsDelivery.Application.Interfaces;
using MsDelivery.Application.Validation;

namespace MsDelivery.Api.Controllers;

/// <summary>
/// Operaciones de última milla: consolidación de órdenes, ejecución en campo,
/// comprobante de entrega (POD) y registro de incidencias.
/// </summary>
[ApiController]
[Route("api/delivery/orders")]
[Produces("application/json")]
public sealed class DispatchOrdersController : ControllerBase
{
    private const long MaxFileBytes = 10 * 1024 * 1024;

    // El límite de petición se coloca por debajo del máximo por defecto de
    // Kestrel (30.000.000 bytes) para que un archivo de 25 MB llegue al
    // controlador y sea rechazado con 400 por PodUploadValidator, no con 413.
    private const long MaxRequestBytes = 28 * 1024 * 1024;

    private readonly IDispatchService _dispatchService;
    private readonly PodUploadOptions _podUploadOptions;

    public DispatchOrdersController(
        IDispatchService dispatchService,
        IOptions<PodUploadOptions>? podUploadOptions = null)
    {
        _dispatchService = dispatchService;
        _podUploadOptions = podUploadOptions?.Value ?? new PodUploadOptions();
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet("pending")]
    [ProducesResponseType<IReadOnlyList<OrdenDespachoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingOrders(
        [FromQuery] string? distrito,
        CancellationToken cancellationToken)
    {
        var ordenes = await _dispatchService.GetOrdenesPendientesAsync(distrito, cancellationToken);
        return Ok(ordenes);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPost("from-sale")]
    [ProducesResponseType<OrdenDespachoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrderFromSale(
        [FromBody] CreateOrdenFromSaleDto request,
        CancellationToken cancellationToken)
    {
        var orden = await _dispatchService.CreateOrdenFromSaleAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, orden);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPatch("{ordenId:guid}/start-transit")]
    [ProducesResponseType<OrdenDespachoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartTransit(Guid ordenId, CancellationToken cancellationToken)
    {
        var orden = await _dispatchService.StartTransitAsync(ordenId, cancellationToken);
        return Ok(orden);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPost("{ordenId:guid}/pod")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [ProducesResponseType<OrdenDespachoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterPod(
        Guid ordenId,
        [FromForm] RegisterPodForm form,
        CancellationToken cancellationToken)
    {
        if (form.FotoEvidencia is null || form.FotoEvidencia.Length == 0)
            return BuildProblem(400, "Evidencia obligatoria", "La fotografía de evidencia es obligatoria.");

        if (form.FotoEvidencia.Length > _podUploadOptions.MaxPhotoBytes)
            return BuildProblem(400, "Foto demasiado grande", $"La foto de evidencia no puede superar {_podUploadOptions.MaxPhotoBytes / (1024 * 1024)} MB.");

        // Validar TODO antes de escribir archivos: evita huérfanos si el POD es rechazado.
        var coordenadasError = PodUploadValidator.ValidateCoordinates(form.Latitud, form.Longitud, _podUploadOptions);
        if (coordenadasError is not null)
            return BuildProblem(400, "Coordenadas GPS inválidas", coordenadasError);

        var geofenceError = PodUploadValidator.ValidateDistrictDistance(
            form.Latitud, form.Longitud, form.Distrito, _podUploadOptions);
        if (geofenceError is not null)
            return BuildProblem(400, "Coordenadas GPS fuera de la zona", geofenceError);

        await using var fotoStream = new MemoryStream();
        await form.FotoEvidencia.CopyToAsync(fotoStream, cancellationToken);
        fotoStream.Position = 0;

        var imagenError = PodUploadValidator.ValidateImage(fotoStream, _podUploadOptions);
        if (imagenError is not null)
            return BuildProblem(400, "Evidencia inválida", imagenError);

        fotoStream.Position = 0;

        var request = new RegisterPodDto
        {
            FirmaClienteBase64 = form.FirmaClienteBase64,
            FotoStream = fotoStream,
            FotoFileName = SafeFileName(form.FotoEvidencia.FileName, "evidencia.jpg"),
            Latitud = form.Latitud,
            Longitud = form.Longitud,
            Observaciones = form.Observaciones
        };

        var orden = await _dispatchService.RegisterPodAsync(ordenId, request, cancellationToken);
        return Ok(orden);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPost("{ordenId:guid}/fail")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [ProducesResponseType<OrdenDespachoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterFailure(
        Guid ordenId,
        [FromForm] RegisterFailedDeliveryForm form,
        CancellationToken cancellationToken)
    {
        MemoryStream? fotoStream = null;
        try
        {
            if (form.FotoIncidencia is not null)
            {
                if (form.FotoIncidencia.Length > MaxFileBytes)
                    return BuildProblem(400, "Foto demasiado grande", "La foto de incidencia no puede superar los 10 MB.");

                if (form.FotoIncidencia.Length > 0)
                {
                    fotoStream = new MemoryStream();
                    await form.FotoIncidencia.CopyToAsync(fotoStream, cancellationToken);
                    fotoStream.Position = 0;

                    // La extensión declarada no basta: un .exe renombrado .jpg
                    // también debe rechazarse en la incidencia.
                    var imagenError = PodUploadValidator.ValidateImage(
                        fotoStream, _podUploadOptions, "foto de incidencia");
                    if (imagenError is not null)
                    {
                        await fotoStream.DisposeAsync();
                        fotoStream = null;
                        return BuildProblem(400, "Evidencia inválida", imagenError);
                    }

                    fotoStream.Position = 0;
                }
            }

            var request = new RegisterFailedDeliveryDto
            {
                MotivoFallo = form.MotivoFallo,
                FotoStream = fotoStream,
                FotoFileName = fotoStream is null
                    ? null
                    : SafeFileName(form.FotoIncidencia!.FileName, "incidencia.jpg"),
                Reagendar = form.Reagendar
            };

            var orden = await _dispatchService.RegisterFailedDeliveryAsync(ordenId, request, cancellationToken);
            return Ok(orden);
        }
        finally
        {
            if (fotoStream is not null)
                await fotoStream.DisposeAsync();
        }
    }

    private static string SafeFileName(string? fileName, string fallback)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return fallback;

        var normalized = fileName.Replace('\\', '/');
        var name = Path.GetFileName(normalized);
        return string.IsNullOrWhiteSpace(name) ? fallback : name;
    }

    private ObjectResult BuildProblem(int status, string title, string detail) => StatusCode(status, new ProblemDetails
    {
        Status = status,
        Title = title,
        Detail = detail,
        Instance = HttpContext.Request.Path
    });
}

public sealed class RegisterPodForm
{
    [Required]
    public string FirmaClienteBase64 { get; set; } = null!;

    [Required]
    public IFormFile? FotoEvidencia { get; set; }

    // El rango se valida en PodUploadValidator (Lima/Perú + rechazo de 0,0/NaN)
    // para poder devolver un 400 con mensaje claro antes de guardar archivos.
    public double Latitud { get; set; }

    public double Longitud { get; set; }

    /// <summary>Opcional: si el cliente lo envía, el controlador aplica el geofence antes de escribir.</summary>
    [MaxLength(80)]
    public string? Distrito { get; set; }

    [MaxLength(500)]
    public string? Observaciones { get; set; }
}

public sealed class RegisterFailedDeliveryForm
{
    [Required]
    [MaxLength(500)]
    public string MotivoFallo { get; set; } = null!;

    public IFormFile? FotoIncidencia { get; set; }

    public bool Reagendar { get; set; }
}
