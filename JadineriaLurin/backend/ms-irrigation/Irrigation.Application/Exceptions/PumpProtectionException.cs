namespace Irrigation.Application.Exceptions;

/// <summary>
/// Se lanza cuando la protección hidráulica bloquea una apertura.
/// El middleware lo traduce a HTTP 409 Conflict.
/// </summary>
public sealed class PumpProtectionException : Exception
{
    public PumpProtectionException(string message, string tipoAlerta = "PROTECCION_BOMBA")
        : base(message)
    {
        TipoAlerta = tipoAlerta;
    }

    public string TipoAlerta { get; }
}
