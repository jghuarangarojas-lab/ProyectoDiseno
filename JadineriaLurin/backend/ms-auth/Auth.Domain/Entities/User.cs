using System.Text.RegularExpressions;
using Auth.Domain.Common;
using Auth.Domain.Enums;
using Auth.Domain.Exceptions;

namespace Auth.Domain.Entities;

public class User : BaseEntity
{
    public const int MaximoIntentosFallidos = 5;

    // Formato legacy: inicial del nombre + apellido + "@JL" + ROL.
    private static readonly Regex LegacyUsernameRegex = new(
        @"^[a-z]+@JL(ADMIN|CASHIER|BOTANIST|GARDENER|DRIVER|WAREHOUSE|DELIVERY)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Formato simple admitido para los usuarios de prueba del contrato actual.
    private static readonly Regex SimpleUsernameRegex = new(
        @"^[a-zA-Z0-9._-]{3,60}$",
        RegexOptions.Compiled);

    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string NombreCompleto { get; private set; } = string.Empty;
    public string? Telefono { get; private set; }

    public UsuarioEstado Estado { get; private set; } = UsuarioEstado.Activo;

    /// <summary>Se mantiene por compatibilidad con el esquema inicial y consumidores legacy.</summary>
    public bool IsActive { get; private set; }

    public int FailedAttempts { get; private set; }
    public DateTime? FechaBloqueo { get; private set; }

    /// <summary>Alias semántico de FailedAttempts requerido por el contrato de dominio.</summary>
    public int IntentosFallidos => FailedAttempts;

    public int RoleId { get; private set; }
    public Role Role { get; private set; } = null!;

    public ICollection<LoginHistory> LoginHistories { get; private set; } = new List<LoginHistory>();
    public ICollection<TokenRecuperacion> TokensRecuperacion { get; private set; } = new List<TokenRecuperacion>();
    public ICollection<UsuarioRol> UsuarioRoles { get; private set; } = new List<UsuarioRol>();
    public ICollection<UsuarioPermiso> UsuarioPermisos { get; private set; } = new List<UsuarioPermiso>();
    public ICollection<SesionAuditoria> SesionesAuditoria { get; private set; } = new List<SesionAuditoria>();

    private User()
    {
    }

    public static string NormalizeUsername(string username)
    {
        var normalized = (username ?? string.Empty).Trim();
        var separatorIndex = normalized.IndexOf("@JL", StringComparison.OrdinalIgnoreCase);

        if (separatorIndex < 0)
        {
            return normalized.ToLowerInvariant();
        }

        return string.Concat(
            normalized[..separatorIndex].ToLowerInvariant(),
            "@JL",
            normalized[(separatorIndex + 3)..].ToUpperInvariant());
    }

    private static bool IsLegacyUsername(string username) => LegacyUsernameRegex.IsMatch(username);

    public static User Create(
        string username,
        string passwordHash,
        string email,
        string roleName,
        string? nombreCompleto = null,
        string? telefono = null)
    {
        var normalizedUsername = (username ?? string.Empty).Trim();

        if (!IsLegacyUsername(normalizedUsername) && !SimpleUsernameRegex.IsMatch(normalizedUsername))
        {
            throw new DomainException(
                $"El username '{username}' no es válido. Usa un alias alfanumérico o el formato inicial@JLROL.");
        }

        if (string.IsNullOrWhiteSpace(roleName) || !Role.Names.All.Contains(roleName))
        {
            throw new DomainException($"El rol '{roleName}' no es válido.");
        }

        if (IsLegacyUsername(normalizedUsername)
            && !normalizedUsername.EndsWith($"@JL{roleName}", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("El rol embebido en el username no coincide con el rol asignado.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("El hash de la contraseña es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            throw new DomainException($"El correo '{email}' no es válido.");
        }

        return new User
        {
            Username = NormalizeUsername(normalizedUsername),
            PasswordHash = passwordHash,
            Email = email.Trim().ToLowerInvariant(),
            NombreCompleto = string.IsNullOrWhiteSpace(nombreCompleto) ? normalizedUsername : nombreCompleto.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            Estado = UsuarioEstado.Activo,
            IsActive = true,
            FailedAttempts = 0,
            FechaBloqueo = null
        };
    }

    /// <summary>Actualiza la referencia legacy sin validar el sufijo del username.</summary>
    public void SetLegacyRole(Role role)
    {
        if (role is null)
        {
            throw new DomainException("El rol es obligatorio.");
        }

        Role = role;
        RoleId = role.Id;
    }

    public void AssignRole(Role role)
    {
        if (role is null)
        {
            throw new DomainException("El rol es obligatorio.");
        }

        if (IsLegacyUsername(Username))
        {
            var separatorIndex = Username.IndexOf("@JL", StringComparison.OrdinalIgnoreCase);
            var embeddedRole = separatorIndex >= 0 ? Username[(separatorIndex + 3)..] : string.Empty;

            if (!string.Equals(embeddedRole, role.Name, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException("El rol embebido en el username no coincide con el rol asignado.");
            }
        }

        Role = role;
        RoleId = role.Id;
    }

    public void RegistrarIntentoFallido()
    {
        FailedAttempts++;

        if (FailedAttempts >= MaximoIntentosFallidos)
        {
            Estado = UsuarioEstado.Bloqueado;
            IsActive = false;
            FechaBloqueo = DateTime.UtcNow;
        }
    }

    public void RestablecerIntentos()
    {
        FailedAttempts = 0;
    }

    public void DesbloquearUsuario()
    {
        Estado = UsuarioEstado.Activo;
        IsActive = true;
        FechaBloqueo = null;
        FailedAttempts = 0;
    }

    public void IncrementFailedAttempts() => RegistrarIntentoFallido();

    public void ResetFailedAttempts() => RestablecerIntentos();

    public void ChangePassword(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("El hash de la contraseña es obligatorio.");
        }

        PasswordHash = passwordHash;
    }

    /// <summary>
    /// Genera un token de recuperación. Los anteriores se invalidan sólo después
    /// de confirmar que el correo fue entregado: si SMTP falla, el enlace previo
    /// sigue siendo válido y no se deja al usuario sin recuperación posible.
    /// Devuelve el token en claro para enviarlo por correo; en BD sólo su hash.
    /// </summary>
    public TokenRecuperacion GenerarTokenRecuperacion(
        string token,
        DateTime fechaExpiracion,
        string? ipSolicitud = null)
    {
        if (Estado != UsuarioEstado.Activo || !IsActive)
        {
            throw new DomainException("El usuario no está activo y no puede recuperar su contraseña.");
        }

        var recuperacion = TokenRecuperacion.Crear(Id, token, fechaExpiracion, ipSolicitud);
        TokensRecuperacion.Add(recuperacion);
        return recuperacion;
    }

    /// <summary>Invalida los tokens anteriores una vez el nuevo correo fue enviado.</summary>
    public void ConfirmarEnvioRecuperacion(TokenRecuperacion entregado)
    {
        foreach (var tokenVigente in TokensRecuperacion.Where(t => t.EsValido && !ReferenceEquals(t, entregado)))
        {
            tokenVigente.MarcarUsado();
        }
    }

    /// <summary>
    /// Valida el token recibido, lo marca como usado y actualiza el hash de la contraseña.
    /// </summary>
    public void RestablecerContrasena(string nuevoHash, string token)
    {
        if (string.IsNullOrWhiteSpace(nuevoHash))
        {
            throw new DomainException("El hash de la contraseña es obligatorio.");
        }

        var recuperacion = TokensRecuperacion.FirstOrDefault(t => t.CoincideCon(token))
            ?? throw new DomainException("El token de recuperación es inválido o ha expirado.");

        if (!recuperacion.EsValido)
        {
            throw new DomainException("El token de recuperación es inválido o ha expirado.");
        }

        recuperacion.MarcarUsado();
        ChangePassword(nuevoHash);
        DesbloquearUsuario();
    }

    public void Deactivate()
    {
        Estado = UsuarioEstado.Inactivo;
        IsActive = false;
    }

    public void Activate() => DesbloquearUsuario();

    public void UpdateProfile(string nombreCompleto, string? telefono, string email)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto))
        {
            throw new DomainException("El nombre completo es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            throw new DomainException($"El correo '{email}' no es válido.");
        }

        NombreCompleto = nombreCompleto.Trim();
        Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
        Email = email.Trim().ToLowerInvariant();
    }

    public void SetEstado(UsuarioEstado estado)
    {
        switch (estado)
        {
            case UsuarioEstado.Activo:
                DesbloquearUsuario();
                break;
            case UsuarioEstado.Inactivo:
                Estado = UsuarioEstado.Inactivo;
                IsActive = false;
                break;
            case UsuarioEstado.Bloqueado:
                Estado = UsuarioEstado.Bloqueado;
                IsActive = false;
                FechaBloqueo ??= DateTime.UtcNow;
                break;
            default:
                throw new DomainException($"El estado '{estado}' no es válido.");
        }
    }
}
