using System.ComponentModel.DataAnnotations;

namespace Irrigation.Application.DTOs.Requests;

/// <summary>
/// Solicitud enviada por ms-iot cuando se cumple la regla de lecturas consecutivas.
/// </summary>
public sealed record TriggerAutoIrrigationDto : IValidatableObject
{
    public Guid SectorId { get; init; }

    [StringLength(32, MinimumLength = 1, ErrorMessage = "CodigoSector debe tener entre 1 y 32 caracteres.")]
    public string? CodigoSector { get; init; }

    [Range(0, 100, ErrorMessage = "HumedadDetectada debe estar entre 0 y 100.")]
    public decimal HumedadDetectada { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "LecturasConsecutivas debe ser al menos 1.")]
    public int LecturasConsecutivas { get; init; } = 1;

    /// <summary>Duración opcional; si no se envía se usa la del sector.</summary>
    [Range(1, 3600, ErrorMessage = "DuracionSegundos debe estar entre 1 y 3600.")]
    public int? DuracionSegundos { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SectorId == Guid.Empty && string.IsNullOrWhiteSpace(CodigoSector))
        {
            yield return new ValidationResult(
                "SectorId o CodigoSector son obligatorios.",
                new[] { nameof(SectorId), nameof(CodigoSector) });
        }
    }
}
