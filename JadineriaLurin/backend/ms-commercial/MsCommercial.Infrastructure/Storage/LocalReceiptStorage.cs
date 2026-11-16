using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;

namespace MsCommercial.Infrastructure.Storage;

/// <summary>Guarda los tickets PDF en disco y expone una URL pública estable.</summary>
public sealed class LocalReceiptStorage : IReceiptStorage
{
    private readonly string _rootFullPath;
    private readonly string _publicPath;

    public LocalReceiptStorage(IOptions<LocalReceiptStorageOptions> options)
    {
        var value = options.Value;
        _rootFullPath = Path.GetFullPath(string.IsNullOrWhiteSpace(value.RootPath) ? "storage" : value.RootPath);
        _publicPath = string.IsNullOrWhiteSpace(value.PublicPath)
            ? "/api/commercial/invoices"
            : value.PublicPath.TrimEnd('/');
    }

    public async Task<string> SaveAsync(Guid comprobanteId, byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var folder = Path.Combine(_rootFullPath, "receipts");
        Directory.CreateDirectory(folder);

        var fullPath = GetPath(comprobanteId);
        await File.WriteAllBytesAsync(fullPath, content, cancellationToken);

        return $"{_publicPath}/{comprobanteId}/pdf";
    }

    public async Task<byte[]?> ReadAsync(Guid comprobanteId, CancellationToken cancellationToken = default)
    {
        var fullPath = GetPath(comprobanteId);
        if (!File.Exists(fullPath))
            return null;

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }

    private string GetPath(Guid comprobanteId) =>
        Path.Combine(_rootFullPath, "receipts", $"{comprobanteId:N}.pdf");
}
