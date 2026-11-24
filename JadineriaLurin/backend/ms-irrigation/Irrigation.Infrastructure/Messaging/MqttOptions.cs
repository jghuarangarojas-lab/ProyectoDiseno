namespace Irrigation.Infrastructure.Messaging;

public sealed class MqttOptions
{
    public const string SectionName = "Mqtt";

    public bool Enabled { get; set; } = true;
    public string BrokerHost { get; set; } = "localhost";
    public int BrokerPort { get; set; } = 1883;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public int KeepAliveSeconds { get; set; } = 60;
    public int ReconnectDelaySeconds { get; set; } = 5;

    // Topics legacy (compatibilidad con firmware/dashboard anterior).
    public string CommandTopicPrefix { get; set; } = "irrigation/cmd";
    public string CancelTopicPrefix { get; set; } = "irrigation/cancel";
    public string AckTopicFilter { get; set; } = "irrigation/ack/+";

    // Contrato actual de válvulas ESP32.
    public string ValveCommandTopicTemplate { get; set; } = "vivero/valvulas/{codigoSector}/cmd";
    public string ValveAckTopicFilter { get; set; } = "vivero/valvulas/+/ack";
}
