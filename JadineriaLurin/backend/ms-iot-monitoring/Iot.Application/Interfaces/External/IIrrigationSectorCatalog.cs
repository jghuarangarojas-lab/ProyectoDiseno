namespace Iot.Application.Interfaces.External;

/// <summary>
/// Resuelve el identificador interno de un sector a partir de su código legible.
/// Evita que el usuario tenga que escribir un GUID: el catálogo de riego es la
/// fuente de verdad y ms-iot conserva el GUID resultante en sus propias tablas.
/// </summary>
public interface IIrrigationSectorCatalog
{
    Task<Guid?> ResolveSectorIdAsync(string codigoSector, CancellationToken cancellationToken = default);
}
