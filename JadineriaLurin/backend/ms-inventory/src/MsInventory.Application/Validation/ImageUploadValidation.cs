namespace MsInventory.Application.Validation;

/// <summary>
/// Validación compartida de evidencia fotográfica: extensión, tamaño y, sobre
/// todo, los bytes mágicos reales (un .exe renombrado a .jpg se rechaza).
/// Devuelve null cuando el archivo es válido; el mensaje devuelto es seguro
/// para mostrarlo al cliente en un 400.
/// </summary>
public static class ImageUploadValidation
{
    public const long MaxFileSizeBytes = 10L * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    public static string? Validate(Stream content, string? fileName, string fieldName = "La evidencia")
    {
        if (content is null || !content.CanRead || !content.CanSeek)
            return $"{fieldName}: no se pudo leer el archivo para verificarlo.";

        if (string.IsNullOrWhiteSpace(fileName))
            return $"{fieldName}: el nombre del archivo es obligatorio.";

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return $"{fieldName}: extensión '{extension}' no permitida. " +
                   "Formatos válidos: JPG, JPEG, PNG, WEBP o GIF (máx. 10 MB).";
        }

        if (content.Length > MaxFileSizeBytes)
            return $"{fieldName}: el archivo supera el tamaño máximo de 10 MB.";

        var header = new byte[12];
        var originalPosition = content.Position;
        var read = 0;
        while (read < header.Length)
        {
            var current = content.Read(header, read, header.Length - read);
            if (current == 0)
                break;

            read += current;
        }
        content.Position = originalPosition;

        var detected = DetectFormat(header, read);
        if (detected is null)
        {
            return $"{fieldName}: el contenido no es una imagen JPG, PNG, WEBP ni GIF válida " +
                   "(los bytes no coinciden con ningún formato permitido).";
        }

        if (!MatchesExtension(extension, detected))
        {
            return $"{fieldName}: la extensión '{extension}' no coincide con el contenido real ({detected}).";
        }

        return null;
    }

    private static string? DetectFormat(byte[] header, int read)
    {
        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return "jpeg";

        if (read >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return "png";

        if (read >= 12 &&
            header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
            header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P')
            return "webp";

        if (read >= 6 &&
            header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
            (header[5] == (byte)'a') &&
            (header[3] == (byte)'8' && (header[4] == (byte)'7' || header[4] == (byte)'9')))
            return "gif";

        return null;
    }

    private static bool MatchesExtension(string extension, string detected) => detected switch
    {
        "jpeg" => extension is ".jpg" or ".jpeg",
        "png" => extension == ".png",
        "webp" => extension == ".webp",
        "gif" => extension == ".gif",
        _ => false
    };
}
