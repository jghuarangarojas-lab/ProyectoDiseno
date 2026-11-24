namespace Irrigation.Application.DTOs.Responses;

public sealed record HardwareAckEventDto
{
    public Guid OrdenRiegoId { get; init; }
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string ActionAck { get; init; } = string.Empty;
    public bool RelayState { get; init; }
    public string EstadoSector { get; init; } = string.Empty;
    public int SegundosRestantes { get; init; }
    public DateTime ReceivedAtUtc { get; init; }
}
