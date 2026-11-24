namespace MsDelivery.Application.Abstractions;

public sealed record PodPdfData(
    string CodigoConstancia,
    string ClienteNombre,
    string ClienteTelefono,
    string DireccionEntrega,
    string Distrito,
    Guid VentaId,
    DateTime FechaEntrega,
    double Latitud,
    double Longitud,
    byte[] FirmaCliente,
    byte[] FotoEvidencia,
    string? Observaciones);

/// <summary>Compila la constancia de entrega (POD) en PDF.</summary>
public interface IPodPdfGenerator
{
    byte[] Generate(PodPdfData data);
}
