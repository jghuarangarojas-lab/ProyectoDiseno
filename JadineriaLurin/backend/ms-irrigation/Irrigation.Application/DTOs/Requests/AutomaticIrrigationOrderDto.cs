using System.ComponentModel.DataAnnotations;

namespace Irrigation.Application.DTOs.Requests;

public sealed record AutomaticIrrigationOrderDto : IValidatableObject
{
    public Guid SectorId { get; init; }

    [Required(ErrorMessage = "CodigoSector es obligatorio.")]
    [StringLength(32, MinimumLength = 1, ErrorMessage = "CodigoSector debe tener entre 1 y 32 caracteres.")]
    public string CodigoSector { get; init; } = string.Empty;

    [Range(0, 100, ErrorMessage = "HumedadDetectada debe estar entre 0 y 100.")]
    public decimal HumedadDetectada { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "LecturasConsecutivas debe ser al menos 1.")]
    public int LecturasConsecutivas { get; init; }

    [Range(1, 60, ErrorMessage = "RequestedDurationSeconds debe estar entre 1 y 60 segundos.")]
    public int? RequestedDurationSeconds { get; init; } = 15;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SectorId == Guid.Empty)
        {
            yield return new ValidationResult(
                "SectorId es obligatorio.",
                new[] { nameof(SectorId) });
        }
    }
}
