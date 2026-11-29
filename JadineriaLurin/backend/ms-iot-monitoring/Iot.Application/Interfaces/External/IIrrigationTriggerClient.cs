namespace Iot.Application.Interfaces.External;

public sealed record AutomaticIrrigationOrder(
    Guid SectorId,
    string CodigoSector,
    decimal HumedadDetectada,
    int LecturasConsecutivas);

public sealed record AutomaticIrrigationResult(
    bool Succeeded,
    Guid? OrdenRiegoId,
    string? Error,
    bool Suppressed = false);

/// <summary>
/// Disparo síncrono hacia ms-irrigation cuando se cumple la regla de 3 lecturas.
/// </summary>
public interface IIrrigationTriggerClient
{
    Task<AutomaticIrrigationResult> TriggerAutomaticAsync(
        AutomaticIrrigationOrder order,
        CancellationToken cancellationToken = default);
}
