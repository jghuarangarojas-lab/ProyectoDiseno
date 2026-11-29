namespace Irrigation.Application.Messaging;

/// <summary>Comando enviado al ESP32 de una válvula.</summary>
/// <param name="CommandId">Identificador idempotente del comando; el nodo debe devolverlo en el ACK.</param>
/// <param name="Origen">
/// ManualUsuario o AutomaticoIoT. El UNO solo aplica el cierre local por humedad
/// a los riegos automáticos; una orden manual debe regar aunque el FC-28 lea 100 %.
/// El valor por defecto es el seguro (AutomaticoIoT) para no abrir la válvula
/// si un nodo antiguo no recibe este campo.
/// </param>
public sealed record ValveCommandMessage(
    Guid OrdenRiegoId,
    string CodigoSector,
    string Action,
    int? DurationSeconds,
    DateTime TimestampUtc,
    Guid CommandId = default,
    string Origen = "AutomaticoIoT");

/// <summary>ACK publicado por el nodo ESP32.</summary>
public sealed record ValveAckMessage(
    Guid? OrdenRiegoId,
    string CodigoSector,
    string ActionAck,
    bool RelayState,
    DateTime ReceivedAtUtc,
    Guid? CommandId = null);
