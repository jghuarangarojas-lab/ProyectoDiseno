namespace MsServices.Application.Abstractions;

/// <summary>Almacenamiento de archivos técnicos, firmas y contratos PDF.</summary>
public interface IFileStorageService
{
    Task<string> SaveAsync(
        Stream content,
        string fileName,
        string folder,
        CancellationToken cancellationToken = default);

    Task<byte[]> ReadAsync(string fileUrl, CancellationToken cancellationToken = default);

    Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default);
}
