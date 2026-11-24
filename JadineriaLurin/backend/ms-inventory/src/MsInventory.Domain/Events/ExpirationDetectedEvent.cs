namespace MsInventory.Domain.Events;

/// <summary>Evento de dominio para lotes próximos a vencer o ya vencidos.</summary>
public sealed record ExpirationDetectedEvent(
    Guid LoteId,
    string CodigoLote,
    Guid EspecieId,
    int DiasRestantes,
    DateOnly FechaVencimiento,
    string NivelAlerta)
{
    public DateTime DetectedAtUtc { get; } = DateTime.UtcNow;
}
