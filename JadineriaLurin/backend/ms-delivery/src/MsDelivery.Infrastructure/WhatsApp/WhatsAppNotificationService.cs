using MsDelivery.Application.Abstractions;

namespace MsDelivery.Infrastructure.WhatsApp;

/// <summary>
/// Adaptador de mensajería: convierte los eventos de última milla en mensajes
/// de WhatsApp y delega el envío al cliente de la WhatsApp Cloud API.
/// </summary>
public sealed class WhatsAppNotificationService : IWhatsAppNotificationService
{
    private readonly IWhatsAppClient _client;

    public WhatsAppNotificationService(IWhatsAppClient client)
    {
        _client = client;
    }

    public Task NotifyInTransitAsync(
        string telefono,
        string clienteNombre,
        string direccionEntrega,
        CancellationToken cancellationToken = default) =>
        _client.SendTextAsync(
            telefono,
            $"Hola {clienteNombre}, tu pedido de Jardinería Lurín está en camino hacia {direccionEntrega}. " +
            "Te avisaremos en cuanto sea entregado. ¡Gracias por tu compra!",
            cancellationToken);

    public Task NotifyDeliveredAsync(
        string telefono,
        string clienteNombre,
        DateTime fechaEntrega,
        string constanciaPdfUrl,
        CancellationToken cancellationToken = default) =>
        _client.SendTextAsync(
            telefono,
            $"Hola {clienteNombre}, tu pedido de Jardinería Lurín fue entregado el {fechaEntrega:dd/MM/yyyy HH:mm}. " +
            $"Constancia de entrega: {constanciaPdfUrl}. ¡Gracias por confiar en nosotros!",
            cancellationToken);

    public Task NotifyFailedAsync(
        string telefono,
        string clienteNombre,
        string motivoFallo,
        bool reagendado,
        CancellationToken cancellationToken = default) =>
        _client.SendTextAsync(
            telefono,
            reagendado
                ? $"Hola {clienteNombre}, no pudimos entregar tu pedido ({motivoFallo}). " +
                  "Lo hemos devuelto a la cola de despacho para reprogramar tu entrega."
                : $"Hola {clienteNombre}, no pudimos entregar tu pedido ({motivoFallo}). " +
                  "Por favor contáctanos para coordinar una nueva entrega.",
            cancellationToken);
}
