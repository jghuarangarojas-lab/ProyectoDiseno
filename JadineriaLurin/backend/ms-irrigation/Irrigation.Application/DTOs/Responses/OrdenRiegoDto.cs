namespace Irrigation.Application.DTOs.Responses;

public sealed record OrdenRiegoDto
{
    public Guid Id { get; init; }
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public string Origen { get; init; } = string.Empty;
    public Guid? UsuarioId { get; init; }
    public decimal? HumedadInicial { get; init; }
    public int DuracionSolicitadaSegundos { get; init; }
    public int? DuracionRealSegundos { get; init; }
    public DateTime FechaSolicitud { get; init; }
    public DateTime? FechaInicioReal { get; init; }
    public DateTime? FechaFinReal { get; init; }
    public string EstadoOrden { get; init; } = string.Empty;
    public bool AckAperturaRecibido { get; init; }
    public bool AckCierreRecibido { get; init; }
    public string? MotivoCancelacion { get; init; }
}
