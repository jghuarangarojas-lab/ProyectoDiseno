using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using MsCommercial.Application.Abstractions;

namespace MsCommercial.Infrastructure.Storage;

/// <summary>
/// Outbox basado en archivos JSON dentro del root de <see cref="LocalReceiptStorage"/>.
///
/// ¿Por qué un archivo y no una tabla? La corrección del módulo tiene prohibido
/// modificar migraciones/esquema de BD (no hay columna para el estado de venta).
/// El volumen <c>commercial_storage</c> ya está montado para los comprobantes, así
/// que el subdirectorio <c>outbox</c> ofrece persistencia entre reinicios sin
/// tocar PostgreSQL. La escritura es atómica (temp + Move) y se protege con un
/// lock en proceso; el índice único de sale_code evita duplicados entre pods.
/// </summary>
public sealed class FilePendingDeliveryOutbox : IPendingDeliveryOutbox
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _sync = new();
    private readonly string _folder;

    public FilePendingDeliveryOutbox(IOptions<LocalReceiptStorageOptions> options)
    {
        var root = options.Value.RootPath;
        if (string.IsNullOrWhiteSpace(root))
            root = "storage";

        _folder = Path.Combine(Path.GetFullPath(root), "outbox");
    }

    public Task SaveAsync(PendingDeliveryRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        lock (_sync)
        {
            Directory.CreateDirectory(_folder);
            var destination = GetPath(record.VentaId);
            var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";

            var json = JsonSerializer.Serialize(record, JsonOptions);
            File.WriteAllText(temporary, json);
            File.Move(temporary, destination, overwrite: true);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<PendingDeliveryRecord>> ListAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (!Directory.Exists(_folder))
                return Task.FromResult<IReadOnlyList<PendingDeliveryRecord>>(Array.Empty<PendingDeliveryRecord>());

            var registros = new List<PendingDeliveryRecord>();
            foreach (var file in Directory.EnumerateFiles(_folder, "*.json"))
            {
                var record = Leer(file);
                if (record is not null)
                    registros.Add(record);
            }

            return Task.FromResult<IReadOnlyList<PendingDeliveryRecord>>(
                registros.OrderByDescending(r => r.UpdatedAtUtc).ToList());
        }
    }

    public Task<PendingDeliveryRecord?> GetByVentaIdAsync(Guid ventaId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var path = GetPath(ventaId);
            return Task.FromResult(File.Exists(path) ? Leer(path) : null);
        }
    }

    public async Task<PendingDeliveryRecord?> GetByIdempotencyKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        // Pocos registros pendientes: se recorren los JSON en lugar de añadir un
        // índice/aliases que obligaría a sincronizar dos archivos.
        var registros = await ListAsync(cancellationToken);
        return registros.FirstOrDefault(r =>
            string.Equals(r.IdempotencyKey, key, StringComparison.Ordinal));
    }

    public Task RemoveAsync(Guid ventaId, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var path = GetPath(ventaId);
            if (File.Exists(path))
                File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string GetPath(Guid ventaId) => Path.Combine(_folder, $"{ventaId:N}.json");

    private static PendingDeliveryRecord? Leer(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<PendingDeliveryRecord>(
                File.ReadAllText(path), JsonOptions);
        }
        catch (JsonException)
        {
            // Un archivo corrupto no debe bloquear el reintento del resto.
            return null;
        }
    }
}
