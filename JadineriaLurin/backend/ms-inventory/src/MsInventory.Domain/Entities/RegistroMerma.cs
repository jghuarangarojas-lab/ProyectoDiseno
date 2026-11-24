using MsInventory.Domain.Enums;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Domain.Entities;

/// <summary>
/// Baja de inventario vivo. La evidencia fotográfica es obligatoria por trazabilidad fitosanitaria.
/// </summary>
public class RegistroMerma
{
    public Guid Id { get; set; }
    public Guid LoteId { get; set; }
    public int CantidadAfectada { get; set; }
    public CausaMerma Causa { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string EvidenciaFotograficaUrl { get; set; } = null!;
    public string? Observaciones { get; set; }
    public Guid RegistradoPorUserId { get; set; }

    public LoteCultivo? Lote { get; set; }

    public static RegistroMerma Crear(
        Guid loteId,
        int cantidadAfectada,
        CausaMerma causa,
        string evidenciaFotograficaUrl,
        Guid registradoPorUserId,
        string? observaciones = null)
    {
        if (loteId == Guid.Empty)
            throw new DomainException("El lote de la merma es obligatorio.");
        if (cantidadAfectada <= 0)
            throw new DomainException("La cantidad afectada debe ser mayor a cero.");
        if (string.IsNullOrWhiteSpace(evidenciaFotograficaUrl))
            throw new DomainException(
                "La evidencia fotográfica es obligatoria para aprobar la baja de inventario vivo.");
        if (registradoPorUserId == Guid.Empty)
            throw new DomainException("No se pudo identificar al usuario registrador desde el token JWT.");

        return new RegistroMerma
        {
            Id = Guid.NewGuid(),
            LoteId = loteId,
            CantidadAfectada = cantidadAfectada,
            Causa = causa,
            FechaRegistro = DateTime.UtcNow,
            EvidenciaFotograficaUrl = evidenciaFotograficaUrl.Trim(),
            Observaciones = string.IsNullOrWhiteSpace(observaciones) ? null : observaciones.Trim(),
            RegistradoPorUserId = registradoPorUserId
        };
    }
}
