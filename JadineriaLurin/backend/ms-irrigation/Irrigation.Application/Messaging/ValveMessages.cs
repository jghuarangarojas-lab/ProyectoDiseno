namespace Irrigation.Application.Messaging;

/// <summary>Comando enviado al ESP32 de una válvula.</summary>
/// <param name="CommandId">Identificador idempotente del comando; el nodo debe devolverlo en el ACK.</param>
public sealed record ValveCommandMessage(
    Guid OrdenRiegoId,
    string CodigoSector,
    string Action,
    int? DurationSeconds,
    DateTime TimestampUtc,
    Guid CommandId = default);

/// <summary>ACK publicado por el nodo ESP32.</summary>
public sealed record ValveAckMessage(
    Guid? OrdenRiegoId,
    string CodigoSector,
    string ActionAck,
    bool RelayState,
    DateTime ReceivedAtUtc,
    Guid? CommandId = null);
