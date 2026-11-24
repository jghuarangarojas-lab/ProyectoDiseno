namespace Iot.Application.DTOs.Responses;

public sealed record TriggerEventDto
{
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public decimal HumedadDetectada { get; init; }
    public int LecturasConsecutivas { get; init; }
    public DateTime DisparadoEn { get; init; }
    public Guid? OrdenRiegoId { get; init; }
}
