using System.ComponentModel.DataAnnotations;

namespace Irrigation.Application.DTOs.Requests;

public sealed record PumpConfigUpdateDto
{
    [Range(1, 32)]
    public int MaxValvulasSimultaneas { get; init; }

    [Range(0, 240)]
    public int TiempoEnfriamientoMinutos { get; init; }

    [Range(1, 7200)]
    public int MaxDuracionContinuaSegundos { get; init; }

    [Range(1, 300)]
    public int? TimeoutAckSegundos { get; init; }
}
