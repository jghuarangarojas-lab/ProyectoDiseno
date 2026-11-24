using System.ComponentModel.DataAnnotations;

namespace Irrigation.Application.DTOs.Requests;

public sealed record TriggerManualIrrigationDto
{
    public Guid SectorId { get; init; }

    [Range(1, 3600, ErrorMessage = "DuracionSegundos debe estar entre 1 y 3600.")]
    public int DuracionSegundos { get; init; }
}
