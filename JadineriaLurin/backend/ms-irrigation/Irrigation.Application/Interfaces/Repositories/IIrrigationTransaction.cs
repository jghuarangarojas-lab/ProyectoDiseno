namespace Irrigation.Application.Interfaces.Repositories;

/// <summary>
/// Transacción de base de datos usada para serializar decisiones hidráulicas
/// (reserva de capacidad de la bomba) entre réplicas del servicio.
/// </summary>
public interface IIrrigationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}
