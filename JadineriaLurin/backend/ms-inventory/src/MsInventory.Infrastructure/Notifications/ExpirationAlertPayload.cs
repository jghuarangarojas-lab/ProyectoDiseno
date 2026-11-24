namespace MsInventory.Infrastructure.Notifications;

public sealed record ExpirationAlertPayload(
    Guid LoteId,
    string CodigoLote,
    Guid EspecieId,
    int DiasRestantes,
    DateOnly FechaVencimiento,
    string NivelAlerta,
    DateTime DetectedAtUtc);
