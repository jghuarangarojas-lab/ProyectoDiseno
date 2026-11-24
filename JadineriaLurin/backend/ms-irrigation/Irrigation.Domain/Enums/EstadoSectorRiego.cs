namespace Irrigation.Domain.Enums;

/// <summary>
/// Ciclo de vida de una válvula/sector de riego, incluyendo los estados de espera de ACK.
/// </summary>
public enum EstadoSectorRiego
{
    Reposo,
    EsperandoAckApertura,
    Regando,
    EsperandoAckCierre,
    BloqueadoManual,
    FalloHardware
}
