using System.ComponentModel.DataAnnotations;

namespace Irrigation.Application.DTOs.Requests;

public sealed record CreateSectorRiegoDto
{
    [Required]
    [StringLength(32, MinimumLength = 1)]
    public string CodigoSector { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string NombreSector { get; init; } = string.Empty;

    [Range(1, 3600)]
    public int DuracionDefectoSegundos { get; init; } = 300;
}
