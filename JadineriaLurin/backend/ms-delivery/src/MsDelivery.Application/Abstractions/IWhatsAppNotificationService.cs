namespace MsDelivery.Application.Abstractions;

/// <summary>Notificaciones de negocio de última milla enviadas por WhatsApp.</summary>
public interface IWhatsAppNotificationService
{
    Task NotifyInTransitAsync(
        string telefono,
        string clienteNombre,
        string direccionEntrega,
        CancellationToken cancellationToken = default);

    Task NotifyDeliveredAsync(
        string telefono,
        string clienteNombre,
        DateTime fechaEntrega,
        string constanciaPdfUrl,
        CancellationToken cancellationToken = default);

    Task NotifyFailedAsync(
        string telefono,
        string clienteNombre,
        string motivoFallo,
        bool reagendado,
        CancellationToken cancellationToken = default);
}
