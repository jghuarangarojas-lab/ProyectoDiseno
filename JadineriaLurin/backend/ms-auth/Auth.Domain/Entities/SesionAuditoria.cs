using Auth.Domain.Common;

namespace Auth.Domain.Entities;

/// <summary>Bitácora inmutable de intentos de acceso.</summary>
public class SesionAuditoria : BaseEntity
{
    public int? UsuarioId { get; private set; }
    public User? Usuario { get; private set; }

    public string UsernameIntentado { get; private set; } = string.Empty;
    public DateTime FechaInicio { get; private set; }
    public DateTime? FechaExpiracion { get; private set; }
    public string DireccionIp { get; private set; } = string.Empty;
    public string UserAgent { get; private set; } = string.Empty;
    public string? TokenJwtId { get; private set; }
    public bool Exitoso { get; private set; }
    public string? MotivoFallo { get; private set; }
    public bool Revocado { get; private set; }

    private SesionAuditoria()
    {
    }

    private SesionAuditoria(
        int? usuarioId,
        string usernameIntentado,
        string direccionIp,
        string userAgent,
        bool exitoso,
        string? motivoFallo,
        string? tokenJwtId,
        DateTime? fechaExpiracion)
    {
        UsuarioId = usuarioId;
        UsernameIntentado = usernameIntentado;
        DireccionIp = direccionIp;
        UserAgent = userAgent;
        Exitoso = exitoso;
        MotivoFallo = motivoFallo;
        TokenJwtId = tokenJwtId;
        FechaExpiracion = fechaExpiracion;
        FechaInicio = DateTime.UtcNow;
    }

    public static SesionAuditoria Fallida(
        int? usuarioId,
        string usernameIntentado,
        string direccionIp,
        string userAgent,
        string motivoFallo) =>
        new(usuarioId, usernameIntentado, direccionIp, userAgent, false, motivoFallo, null, null);

    public static SesionAuditoria Exitosa(
        int usuarioId,
        string usernameIntentado,
        string direccionIp,
        string userAgent,
        string tokenJwtId,
        DateTime fechaExpiracion) =>
        new(usuarioId, usernameIntentado, direccionIp, userAgent, true, null, tokenJwtId, fechaExpiracion);

    public void Revocar() => Revocado = true;
}
