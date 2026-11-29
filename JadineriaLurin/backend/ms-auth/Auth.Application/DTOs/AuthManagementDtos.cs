using System.ComponentModel.DataAnnotations;

namespace Auth.Application.DTOs;

public class AuthenticatedUserDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public List<string> Permisos { get; set; } = new();
}

public class UserProfileDto : AuthenticatedUserDto
{
    public string? Telefono { get; set; }
    public string Estado { get; set; } = "Activo";
}

public class UsuarioSummaryDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string Estado { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public int IntentosFallidos { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserLookupDto
{
    public Guid Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
}

public class CreateUsuarioDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    public List<Guid> RolesIds { get; set; } = new();
}

public class UpdateUsuarioDto
{
    [Required]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }
    public List<Guid> RolesIds { get; set; } = new();
}

public class UpdateUserStatusDto
{
    [Required]
    public string Estado { get; set; } = "Activo";
}

public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateOwnProfileDto
{
    [Required]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }
}

public class PermisoDto
{
    public Guid Id { get; set; }
    public string CodigoPermiso { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public class RolDetailDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public List<PermisoDto> Permisos { get; set; } = new();
}

public class UpdateRolePermissionsDto
{
    public List<Guid> PermisosIds { get; set; } = new();
}

public class SesionAuditoriaDto
{
    public Guid Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string UsernameIntentado { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaExpiracion { get; set; }
    public string DireccionIp { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string? TokenJwtId { get; set; }
    public bool Exitoso { get; set; }
    public string? MotivoFallo { get; set; }
    public bool Revocado { get; set; }
}

public class UsuarioPermisoItemDto
{
    public Guid PermisoId { get; set; }
    public string Tipo { get; set; } = "Grant";
}

public class UpdateUsuarioPermisosDto
{
    public List<UsuarioPermisoItemDto> Items { get; set; } = new();
}

public class UsuarioPermisoDetalleDto
{
    public Guid PermisoId { get; set; }
    public string CodigoPermiso { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
}

public class UsuarioPermisosDto
{
    public Guid UsuarioId { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<PermisoDto> PermisosRol { get; set; } = new();
    public List<UsuarioPermisoDetalleDto> Ajustes { get; set; } = new();
    public List<string> PermisosEfectivos { get; set; } = new();
}
