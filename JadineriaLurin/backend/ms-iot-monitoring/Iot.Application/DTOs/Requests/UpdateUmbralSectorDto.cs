using System.ComponentModel.DataAnnotations;

namespace Iot.Application.DTOs.Requests;

public sealed record UpdateUmbralSectorDto
{
    [Range(0, 100)]
    public decimal UmbralHumedadMinima { get; init; }

    [Range(0, 100)]
    public decimal UmbralHumedadMaxima { get; init; }

    [Range(-10, 65)]
    public decimal TempAlertaMaxima { get; init; }

    public bool RiegoAutomaticoHabilitado { get; init; }
}
