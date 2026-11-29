using System.Text;
using System.Text.Json;
using Irrigation.Application.Interfaces.Services;
using Irrigation.Application.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;

namespace Irrigation.Infrastructure.Messaging;

/// <summary>
/// Suscriptor de confirmaciones físicas publicadas por los ESP32 en
/// vivero/valvulas/{codigoSector}/ack con QoS 1.
/// </summary>
public sealed class ValveAckSubscriber : BackgroundService
{
    private readonly IMqttClient _client = new MqttFactory().CreateMqttClient();
    private readonly MqttOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ValveAckSubscriber> _logger;
    private CancellationToken _lifetimeToken = CancellationToken.None;

    public ValveAckSubscriber(
        IOptions<MqttOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<ValveAckSubscriber> logger)
    {
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;

        _client.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
        _client.DisconnectedAsync += args =>
        {
            _logger.LogWarning("Suscriptor de ACKs de válvula desconectado ({Reason})", args.Reason);
            return Task.CompletedTask;
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _lifetimeToken = stoppingToken;

        if (!_options.Enabled)
        {
            _logger.LogWarning("MQTT deshabilitado: no se escucharán ACKs de válvulas");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_client.IsConnected)
                {
                    await ConnectAndSubscribeAsync(stoppingToken);
                }

                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Fallo en el ciclo de conexión del suscriptor de ACKs de válvula");

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_options.ReconnectDelaySeconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        if (_client.IsConnected)
        {
            await _client.DisconnectAsync();
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _client.ApplicationMessageReceivedAsync -= OnMessageReceivedAsync;
        await base.StopAsync(cancellationToken);
    }

    private async Task ConnectAndSubscribeAsync(CancellationToken cancellationToken)
    {
        var optionsBuilder = new MqttClientOptionsBuilder()
            .WithTcpServer(_options.BrokerHost, _options.BrokerPort)
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(_options.KeepAliveSeconds));

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            optionsBuilder.WithCredentials(_options.Username, _options.Password ?? string.Empty);
        }

        await _client.ConnectAsync(optionsBuilder.Build(), cancellationToken);

        var subscribeOptions = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(filter => filter
                .WithTopic(_options.ValveAckTopicFilter)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce))
            .Build();

        await _client.SubscribeAsync(subscribeOptions, cancellationToken);

        _logger.LogInformation(
            "Suscrito a ACKs de válvula en '{Topic}' ({Host}:{Port})",
            _options.ValveAckTopicFilter,
            _options.BrokerHost,
            _options.BrokerPort);
    }

    private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        try
        {
            var payload = Encoding.UTF8.GetString(args.ApplicationMessage.PayloadSegment.ToArray());
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            var codigoSector = GetString(root, "codigoSector") ?? ExtractSectorFromTopic(args.ApplicationMessage.Topic);
            if (string.IsNullOrWhiteSpace(codigoSector))
            {
                _logger.LogWarning("ACK recibido sin sector identificable en {Topic}", args.ApplicationMessage.Topic);
                return;
            }

            Guid? ordenId = null;
            var ordenTexto = GetString(root, "ordenRiegoId") ?? GetString(root, "orderRiegoId");
            if (Guid.TryParse(ordenTexto, out var parsedId))
            {
                ordenId = parsedId;
            }

            Guid? commandId = null;
            var commandIdTexto = GetString(root, "commandId");
            if (Guid.TryParse(commandIdTexto, out var parsedCommandId))
            {
                commandId = parsedCommandId;
            }

            var actionAck = GetString(root, "actionAck") ?? GetString(root, "action") ?? string.Empty;
            var relayState = false;
            if (root.TryGetProperty("relayState", out var relayElement))
            {
                relayState = relayElement.ValueKind switch
                {
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.String => bool.TryParse(relayElement.GetString(), out var parsedBool) && parsedBool,
                    JsonValueKind.Number => relayElement.TryGetInt32(out var number) && number != 0,
                    _ => false
                };
            }

            var ack = new ValveAckMessage(ordenId, codigoSector, actionAck, relayState, DateTime.UtcNow, commandId);

            using var scope = _scopeFactory.CreateScope();
            var controlService = scope.ServiceProvider.GetRequiredService<IIrrigationControlService>();
            await controlService.HandleValveAckAsync(ack, _lifetimeToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error al procesar ACK de válvula en {Topic}", args.ApplicationMessage.Topic);
        }
    }

    private static string? GetString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element))
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
    }

    private static string? ExtractSectorFromTopic(string topic)
    {
        var parts = topic.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3 && parts[0].Equals("vivero", StringComparison.OrdinalIgnoreCase)
            ? parts[2]
            : null;
    }
}
