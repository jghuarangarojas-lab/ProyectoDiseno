namespace Irrigation.Application.Interfaces.Services;

/// <summary>
/// Serializa las operaciones que evalúan la protección de la bomba para evitar
/// que dos solicitudes concurrentes superen el límite de válvulas simultáneas.
/// </summary>
public interface IIrrigationOperationGate
{
    Task<IDisposable> AcquireAsync(CancellationToken cancellationToken = default);
}
