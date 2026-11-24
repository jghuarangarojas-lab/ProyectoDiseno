namespace Iot.Domain.Enums;

/// <summary>
/// Estado de conexión reportado por un nodo ESP32 hacia el tablero en tiempo real.
/// Se mantiene <see cref="DeviceStatus"/> para compatibilidad con la API anterior.
/// </summary>
public enum ConnectionStatus
{
    EnLinea,
    Desconectado,
    BateriaBaja
}
