namespace MsCommercial.Application.Common;

/// <summary>
/// Configuración del adaptador SUNAT. Con <see cref="Mock"/> activo el envío se
/// simula localmente (apto para demostraciones) respetando estados y CDR.
/// </summary>
public sealed class SunatOptions
{
    public const string SectionName = "Sunat";

    public bool Mock { get; set; } = true;

    /// <summary>Latencia simulada del OSE/PSE en milisegundos.</summary>
    public int SimulatedLatencyMs { get; set; } = 250;

    /// <summary>Timeout del envío HTTP al OSE. Configurable con Sunat__TimeoutSeconds.</summary>
    public int TimeoutSeconds { get; set; } = 4;

    /// <summary>Fuerza que todo comprobante quede en contingencia (pruebas de reenvío).</summary>
    public bool ForceContingency { get; set; }

    /// <summary>Probabilidad (0-1) de rechazo simulado. 0 = siempre aceptado.</summary>
    public double RejectionRate { get; set; }

    public string Environment { get; set; } = "beta";

    public string? OseEndpoint { get; set; }

    public string? OseToken { get; set; }
}
