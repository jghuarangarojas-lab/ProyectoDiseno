using Iot.Domain.Entities;

namespace Iot.Application.DTOs.Responses;

public sealed record ReglaUmbralSectorDto
{
    public Guid Id { get; init; }
    public Guid SectorId { get; init; }
    public string CodigoSector { get; init; } = string.Empty;
    public decimal UmbralHumedadMinima { get; init; }
    public decimal UmbralHumedadMaxima { get; init; }
    public decimal TempAlertaMaxima { get; init; }
    public int LecturasConsecutivasBajoUmbral { get; init; }
    public bool RiegoAutomaticoHabilitado { get; init; }
    public DateTime? UltimoDisparoRiego { get; init; }

    public static ReglaUmbralSectorDto From(ReglaUmbralSector rule)
    {
        return new ReglaUmbralSectorDto
        {
            Id = rule.Id,
            SectorId = rule.SectorId,
            CodigoSector = rule.CodigoSector,
            UmbralHumedadMinima = rule.UmbralHumedadMinima,
            UmbralHumedadMaxima = rule.UmbralHumedadMaxima,
            TempAlertaMaxima = rule.TempAlertaMaxima,
            LecturasConsecutivasBajoUmbral = rule.LecturasConsecutivasBajoUmbral,
            RiegoAutomaticoHabilitado = rule.RiegoAutomaticoHabilitado,
            UltimoDisparoRiego = rule.UltimoDisparoRiego
        };
    }
}
