using Auth.Domain.Common;

namespace Auth.Domain.Entities;

public class RolPermiso : BaseEntity
{
    public int RolId { get; private set; }
    public Role Rol { get; private set; } = null!;

    public int PermisoId { get; private set; }
    public Permiso Permiso { get; private set; } = null!;

    private RolPermiso()
    {
    }

    public RolPermiso(int rolId, int permisoId)
    {
        RolId = rolId;
        PermisoId = permisoId;
    }
}
