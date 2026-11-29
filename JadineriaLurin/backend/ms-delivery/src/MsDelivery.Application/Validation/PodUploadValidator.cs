using System.Globalization;

namespace MsDelivery.Application.Validation;

/// <summary>
/// Validaciones de la evidencia POD que deben ejecutarse ANTES de escribir
/// cualquier archivo en almacenamiento, para no dejar archivos huérfanos.
/// </summary>
public static class PodUploadValidator
{
    /// <summary>
    /// Comprueba tamaño y magic bytes reales de una imagen JPEG, PNG o WEBP.
    /// Devuelve null cuando la imagen es válida; en caso contrario devuelve un
    /// mensaje listo para el cliente. El stream queda en su posición original.
    /// </summary>
    public static string? ValidateImage(Stream stream, PodUploadOptions options, string campo = "fotografía de evidencia")
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(options);

        if (stream.CanSeek && stream.Length > options.MaxPhotoBytes)
        {
            return $"La {campo} no puede superar {options.MaxPhotoBytes / (1024 * 1024)} MB.";
        }

        var posicionOriginal = stream.CanSeek ? stream.Position : 0;
        var cabecera = new byte[12];
        var leidos = 0;
        while (leidos < cabecera.Length)
        {
            var leidosAhora = stream.Read(cabecera, leidos, cabecera.Length - leidos);
            if (leidosAhora == 0)
            {
                break;
            }

            leidos += leidosAhora;
        }

        if (stream.CanSeek)
        {
            stream.Position = posicionOriginal;
        }

        if (!TryDetectExtension(cabecera, leidos, out _))
        {
            return $"La {campo} debe ser una imagen JPEG, PNG o WEBP válida; el tipo real del archivo no coincide con una imagen permitida.";
        }

        return null;
    }

    /// <summary>
    /// Devuelve la extensión coherente con los magic bytes detectados.
    /// </summary>
    public static string? DetectExtension(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var posicionOriginal = stream.CanSeek ? stream.Position : 0;
        var cabecera = new byte[12];
        var leidos = 0;
        while (leidos < cabecera.Length)
        {
            var leidosAhora = stream.Read(cabecera, leidos, cabecera.Length - leidos);
            if (leidosAhora == 0)
            {
                break;
            }

            leidos += leidosAhora;
        }

        if (stream.CanSeek)
        {
            stream.Position = posicionOriginal;
        }

        return TryDetectExtension(cabecera, leidos, out var extension) ? extension : null;
    }

    /// <summary>
    /// Rechaza coordenadas (0,0), NaN/Infinity y puntos fuera del perímetro
    /// razonable de Lima/Perú configurado en <see cref="PodUploadOptions"/>.
    /// </summary>
    public static string? ValidateCoordinates(double latitud, double longitud, PodUploadOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (double.IsNaN(latitud) || double.IsInfinity(latitud) ||
            double.IsNaN(longitud) || double.IsInfinity(longitud))
        {
            return "Las coordenadas GPS no pueden ser NaN ni infinitas.";
        }

        if (latitud == 0d && longitud == 0d)
        {
            return "Las coordenadas GPS (0,0) no son válidas para una entrega en Lima.";
        }

        if (latitud < options.MinLatitude || latitud > options.MaxLatitude ||
            longitud < options.MinLongitude || longitud > options.MaxLongitude)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"Las coordenadas GPS deben estar dentro del perímetro de Lima/Perú " +
                $"(latitud {options.MinLatitude:0.##} a {options.MaxLatitude:0.##}, " +
                $"longitud {options.MinLongitude:0.##} a {options.MaxLongitude:0.##}).");
        }

        return null;
    }

    /// <summary>
    /// Geofence del POD: además del rectángulo de Lima, la coordenada debe caer
    /// dentro del radio configurado para el distrito de la orden. Devuelve null
    /// cuando no hay centro configurado (no se inventa una ubicación).
    /// </summary>
    public static string? ValidateDistrictDistance(
        double latitud,
        double longitud,
        string? distrito,
        PodUploadOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(distrito) ||
            !options.DistrictCenters.TryGetValue(distrito.Trim(), out var centro) ||
            centro is null)
        {
            return null;
        }

        var distancia = DistanciaKm(latitud, longitud, centro.Latitud, centro.Longitud);
        if (distancia <= options.MaxDistanceKm)
            return null;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"Las coordenadas están a {distancia:0.0} km del distrito '{distrito}'; el máximo permitido es {options.MaxDistanceKm:0.0} km.");
    }

    /// <summary>Distancia Haversine en kilómetros entre dos puntos WGS84.</summary>
    public static double DistanciaKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double radioTierraKm = 6371.0088;
        var a = GradosARadianes(lat1);
        var b = GradosARadianes(lat2);
        var deltaLat = GradosARadianes(lat2 - lat1);
        var deltaLon = GradosARadianes(lon2 - lon1);

        var h = Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
                Math.Cos(a) * Math.Cos(b) * Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);

        return 2 * radioTierraKm * Math.Asin(Math.Min(1d, Math.Sqrt(h)));
    }

    private static double GradosARadianes(double grados) => grados * Math.PI / 180d;

    private static bool TryDetectExtension(byte[] header, int length, out string extension)
    {
        extension = string.Empty;
        if (length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            extension = ".jpg";
            return true;
        }

        if (length >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            extension = ".png";
            return true;
        }

        if (length >= 12 &&
            header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
            header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
        {
            extension = ".webp";
            return true;
        }

        return false;
    }
}
