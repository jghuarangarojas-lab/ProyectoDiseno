using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MsDelivery.Application.DTOs;
using MsDelivery.Application.Interfaces;
using MsDelivery.Application.Validation;

namespace MsDelivery.Api.Controllers;

[ApiController]
[Route("api/delivery/orders")]
[Produces("application/json")]
public sealed class DeliveryOrdersController : ControllerBase
{
    private const long MaxFileBytes = 10 * 1024 * 1024;

    private readonly IDeliveryService _deliveryService;
    private readonly PodUploadOptions _podUploadOptions;

    public DeliveryOrdersController(
        IDeliveryService deliveryService,
        IOptions<PodUploadOptions>? podUploadOptions = null)
    {
        _deliveryService = deliveryService;
        _podUploadOptions = podUploadOptions?.Value ?? new PodUploadOptions();
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPost]
    [ProducesResponseType<DeliveryOrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrder([FromBody] CreateDeliveryOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await _deliveryService.CreateOrderAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetOrder), new { orderId = order.Id }, order);
    }

    // El contrato "from-sale" ahora pertenece al modelo de última milla.
    // Se conserva el comportamiento anterior bajo una ruta explícita.
    [Authorize(Policy = "delivery.write")]
    [HttpPost("from-sale-legacy")]
    [ProducesResponseType<DeliveryOrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrderFromSale(
        [FromBody] CreateDeliveryOrderFromSaleRequest request,
        CancellationToken cancellationToken)
    {
        var order = await _deliveryService.CreateOrderFromSaleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetOrder), new { orderId = order.Id }, order);
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet]
    [ProducesResponseType<DeliveryOrderPageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrders([FromQuery] DeliveryOrderQuery query, CancellationToken cancellationToken)
    {
        var page = await _deliveryService.GetOrdersAsync(query, cancellationToken);
        return Ok(page);
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet("driver/{driverId:guid}")]
    [ProducesResponseType<IReadOnlyList<DeliveryOrderDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrdersByDriver(Guid driverId, CancellationToken cancellationToken)
    {
        var orders = await _deliveryService.GetOrdersByDriverAsync(driverId, cancellationToken);
        return Ok(orders);
    }

    [Authorize(Policy = "delivery.read")]
    [HttpGet("{orderId:guid}")]
    [ProducesResponseType<DeliveryOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await _deliveryService.GetOrderAsync(orderId, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPut("{orderId:guid}/status")]
    [Consumes("multipart/form-data")]
    // 28 MiB < límite por defecto de Kestrel: un archivo de 25 MB alcanza la
    // validación de magic bytes/tamaño y se rechaza con 400, no con 413.
    [RequestSizeLimit(28 * 1024 * 1024)]
    [ProducesResponseType<DeliveryOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid orderId, [FromForm] UpdateDeliveryOrderStatusForm form, CancellationToken cancellationToken)
    {
        if (form.ProofPhoto is not null && form.ProofPhoto.Length > MaxFileBytes)
            return BuildProblem(StatusCodes.Status400BadRequest, "Foto demasiado grande", "La foto de evidencia no puede superar los 10 MB.");

        if (form.DigitalSignature is not null && form.DigitalSignature.Length > MaxFileBytes)
            return BuildProblem(StatusCodes.Status400BadRequest, "Firma demasiado grande", "La firma digital no puede superar los 10 MB.");

        var command = new UpdateDeliveryOrderStatusCommand
        {
            Status = form.Status,
            FailureReason = form.FailureReason
        };

        if (form.ProofPhoto is not null)
        {
            var photoStream = new MemoryStream();
            await form.ProofPhoto.CopyToAsync(photoStream, cancellationToken);
            photoStream.Position = 0;

            var error = PodUploadValidator.ValidateImage(photoStream, _podUploadOptions, "foto de evidencia");
            if (error is not null)
            {
                await photoStream.DisposeAsync();
                return BuildProblem(StatusCodes.Status400BadRequest, "Evidencia inválida", error);
            }

            photoStream.Position = 0;
            command.ProofPhotoStream = photoStream;
            command.ProofPhotoFileName = PodUploadValidator.DetectExtension(photoStream) is { } extension
                ? Path.ChangeExtension(Path.GetFileName(form.ProofPhoto.FileName), extension)
                : form.ProofPhoto.FileName;
        }

        if (form.DigitalSignature is not null)
        {
            var signatureStream = new MemoryStream();
            await form.DigitalSignature.CopyToAsync(signatureStream, cancellationToken);
            signatureStream.Position = 0;

            var error = PodUploadValidator.ValidateImage(
                signatureStream, _podUploadOptions, "firma digital");
            if (error is not null)
            {
                await signatureStream.DisposeAsync();
                return BuildProblem(StatusCodes.Status400BadRequest, "Firma inválida", error);
            }

            signatureStream.Position = 0;
            command.DigitalSignatureStream = signatureStream;
            command.DigitalSignatureFileName = PodUploadValidator.DetectExtension(signatureStream) is { } extension
                ? Path.ChangeExtension(Path.GetFileName(form.DigitalSignature.FileName), extension)
                : form.DigitalSignature.FileName;
        }

        try
        {
            var order = await _deliveryService.UpdateStatusAsync(orderId, command, cancellationToken);
            return Ok(order);
        }
        finally
        {
            if (command.ProofPhotoStream is not null)
                await command.ProofPhotoStream.DisposeAsync();

            if (command.DigitalSignatureStream is not null)
                await command.DigitalSignatureStream.DisposeAsync();
        }
    }

    [Authorize(Policy = "delivery.write")]
    [HttpPut("{orderId:guid}/driver")]
    [ProducesResponseType<DeliveryOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReassignOrder(Guid orderId, [FromBody] ReassignOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await _deliveryService.ReassignOrderAsync(orderId, request.DriverId, cancellationToken);
        return Ok(order);
    }

    private ObjectResult BuildProblem(int status, string title, string detail) => StatusCode(status, new ProblemDetails
    {
        Status = status,
        Title = title,
        Detail = detail,
        Instance = HttpContext.Request.Path
    });
}

public sealed class UpdateDeliveryOrderStatusForm
{
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = null!;

    [MaxLength(500)]
    public string? FailureReason { get; set; }

    public IFormFile? ProofPhoto { get; set; }

    public IFormFile? DigitalSignature { get; set; }
}
