namespace Irrigation.Application.DTOs.Responses;

public sealed record PumpStatusDto
{
    public Guid Id { get; init; }
    public string NombreBomba { get; init; } = string.Empty;
    public string EstadoBomba { get; init; } = string.Empty;
    public int MaxValvulasSimultaneas { get; init; }
    public int TiempoEnfriamientoMinutos { get; init; }
    public int MaxDuracionContinuaSegundos { get; init; }
    public int TimeoutAckSegundos { get; init; }
    public DateTime? UltimoApagado { get; init; }
    public int ValvulasActivas { get; init; }
    public int SegundosEnfriamientoRestantes { get; init; }
    public bool PuedeRegar { get; init; }
}
