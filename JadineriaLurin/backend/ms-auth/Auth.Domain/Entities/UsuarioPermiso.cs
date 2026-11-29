using Auth.Domain.Common;
using Auth.Domain.Enums;
using Auth.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>
/// Excepción de permiso por usuario. No reemplaza el RBAC: se aplica después
/// de unir los permisos de los roles asignados.
/// </summary>
public class UsuarioPermiso : BaseEntity
{
    public int UsuarioId { get; private set; }
    public User Usuario { get; private set; } = null!;

    public int PermisoId { get; private set; }
    public Permiso Permiso { get; private set; } = null!;

    public PermisoOverride Tipo { get; private set; }

    private UsuarioPermiso()
    {
    }

    public UsuarioPermiso(int usuarioId, int permisoId, PermisoOverride tipo)
    {
        if (usuarioId <= 0 || permisoId <= 0)
        {
            throw new DomainException("El usuario y el permiso son obligatorios.");
        }

        if (!Enum.IsDefined(tipo))
        {
            throw new DomainException("El tipo de ajuste de permiso no es válido.");
        }

        UsuarioId = usuarioId;
        PermisoId = permisoId;
        Tipo = tipo;
    }
}
