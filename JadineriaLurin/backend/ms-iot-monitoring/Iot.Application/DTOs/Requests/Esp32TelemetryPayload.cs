namespace Iot.Application.DTOs.Requests;

/// <summary>Payload JSON publicado por los ESP32 en vivero/telemetria/+.</summary>
public sealed record Esp32TelemetryPayload
{
    public string MacAddress { get; init; } = string.Empty;
    public string CodigoSector { get; init; } = string.Empty;
    public double HumedadSuelo { get; init; }
    public double TemperaturaAire { get; init; }
    public double HumedadAire { get; init; }
    public int BateriaPorcentaje { get; init; }
    public decimal VoltajeBateria { get; init; }
    public string IpLocal { get; init; } = string.Empty;
}
