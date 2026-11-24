namespace Irrigation.Application.Messaging;

/// <summary>Comando enviado al ESP32 de una válvula.</summary>
public sealed record ValveCommandMessage(
    Guid OrdenRiegoId,
    string CodigoSector,
    string Action,
    int? DurationSeconds,
    DateTime TimestampUtc);

/// <summary>ACK publicado por el nodo ESP32.</summary>
public sealed record ValveAckMessage(
    Guid? OrdenRiegoId,
    string CodigoSector,
    string ActionAck,
    bool RelayState,
    DateTime ReceivedAtUtc);
