namespace Iot.Application.DTOs.Responses;

public sealed record SensorAlertDto
{
    public Guid DispositivoId { get; init; }
    public string CodigoNodo { get; init; } = string.Empty;
    public string CodigoSector { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Mensaje { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}
