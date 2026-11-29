namespace Auth.Domain.Enums;

/// <summary>
/// Ajuste específico de un permiso para un usuario, aplicado sobre los permisos
/// heredados de sus roles. Grant agrega el permiso y Deny lo quita.
/// </summary>
public enum PermisoOverride
{
    Grant,
    Deny
}
