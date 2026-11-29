namespace MsDelivery.Application.Validation;

/// <summary>Centro geográfico de referencia de un distrito operativo.</summary>
public sealed class GeoPoint
{
    public double Latitud { get; set; }
    public double Longitud { get; set; }
}

/// <summary>
/// Límites configurables para la evidencia del comprobante de entrega (POD).
/// Los valores por defecto cubren el área operativa de Lima/Perú.
/// Se enlaza desde la sección "Delivery:PodValidation" sin necesidad de tocar Program.cs.
/// </summary>
public sealed class PodUploadOptions
{
    public const string SectionName = "Delivery:PodValidation";

    public long MaxPhotoBytes { get; set; } = 10L * 1024 * 1024;

    public double MinLatitude { get; set; } = -13.5;
    public double MaxLatitude { get; set; } = -11.0;
    public double MinLongitude { get; set; } = -78.0;
    public double MaxLongitude { get; set; } = -75.5;

    /// <summary>Radio máximo permitido alrededor del centro del distrito de entrega.</summary>
    public double MaxDistanceKm { get; set; } = 15;

    /// <summary>
    /// Geofence por distrito. Un punto cualquiera dentro del rectángulo de Lima
    /// ya no basta: la evidencia debe caer cerca de la dirección de la orden.
    /// Se puede ampliar por configuración sin recompilar.
    /// </summary>
    public Dictionary<string, GeoPoint> DistrictCenters { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Lurín"] = new() { Latitud = -12.2815, Longitud = -76.7902 },
        ["Pachacámac"] = new() { Latitud = -12.3030, Longitud = -76.7480 },
        ["Villa El Salvador"] = new() { Latitud = -12.3260, Longitud = -76.9950 },
        ["Miraflores"] = new() { Latitud = -12.1210, Longitud = -77.0290 },
        ["Lima"] = new() { Latitud = -12.0464, Longitud = -77.0428 }
    };
}
