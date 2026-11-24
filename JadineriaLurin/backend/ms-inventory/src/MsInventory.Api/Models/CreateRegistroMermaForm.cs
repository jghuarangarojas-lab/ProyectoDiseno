using System.ComponentModel.DataAnnotations;

namespace MsInventory.Api.Models;

/// <summary>Form multipart: la fotografía de respaldo es obligatoria.</summary>
public sealed class CreateRegistroMermaForm
{
    [Required]
    public Guid LoteId { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int CantidadAfectada { get; set; }

    [Required]
    public string Causa { get; set; } = null!;

    [MaxLength(1000)]
    public string? Observaciones { get; set; }

    [Required]
    public IFormFile? EvidenciaFoto { get; set; }
}
