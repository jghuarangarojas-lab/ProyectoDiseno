using System.Text;

namespace MsServices.Application.Validation;

/// <summary>
/// Comprueba que el contenido real coincide con la extensión declarada. La
/// whitelist de extensiones por sí sola permite subir un .exe renombrado .jpg.
/// </summary>
public static class TechnicalFileValidator
{
    private static readonly HashSet<string> Imagenes = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> Permitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".pdf", ".dwg", ".dxf"
    };

    public static string? Validate(Stream content, string fileName)
    {
        ArgumentNullException.ThrowIfNull(content);

        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (!Permitidas.Contains(extension))
            return $"Extensión de archivo no permitida: '{extension}'.";

        var cabecera = LeerCabecera(content, 256);
        if (cabecera.Length == 0)
            return "El archivo está vacío.";

        var valido = extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => EsJpeg(cabecera),
            ".png" => EsPng(cabecera),
            ".webp" => EsWebp(cabecera),
            ".pdf" => ComienzaCon(cabecera, "%PDF-"),
            ".dwg" => EsDwg(cabecera),
            ".dxf" => EsDxf(cabecera),
            _ => false
        };

        return valido
            ? null
            : $"El contenido del archivo no coincide con la extensión '{extension}'. Se rechaza el archivo por seguridad.";
    }

    private static byte[] LeerCabecera(Stream content, int longitud)
    {
        var posicionOriginal = content.CanSeek ? content.Position : 0;
        var buffer = new byte[longitud];
        var leidos = 0;

        while (leidos < buffer.Length)
        {
            var leidosAhora = content.Read(buffer, leidos, buffer.Length - leidos);
            if (leidosAhora == 0)
                break;

            leidos += leidosAhora;
        }

        if (content.CanSeek)
            content.Position = posicionOriginal;

        return buffer[..leidos];
    }

    private static bool EsJpeg(byte[] h) =>
        h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;

    private static bool EsPng(byte[] h) =>
        h.Length >= 8 &&
        h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 &&
        h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A;

    private static bool EsWebp(byte[] h) =>
        h.Length >= 12 &&
        h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
        h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50;

    private static bool EsDwg(byte[] h) =>
        h.Length >= 4 && h[0] == (byte)'A' && h[1] == (byte)'C' &&
        char.IsDigit((char)h[2]) && char.IsDigit((char)h[3]);

    private static bool EsDxf(byte[] h)
    {
        var texto = Encoding.ASCII.GetString(h);
        return texto.Contains("SECTION", StringComparison.OrdinalIgnoreCase) ||
               texto.Contains("AutoCAD", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ComienzaCon(byte[] h, string prefijo) =>
        Encoding.ASCII.GetString(h, 0, Math.Min(h.Length, prefijo.Length))
            .StartsWith(prefijo, StringComparison.OrdinalIgnoreCase);

    /// <summary>Extensiones de imagen permitidas, expuestas para los renders 3D.</summary>
    public static bool EsImagen(string extension) => Imagenes.Contains(extension);
}
