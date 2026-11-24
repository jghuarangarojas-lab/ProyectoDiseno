using Auth.Domain.Common;

namespace Auth.Domain.Entities;

public class UsuarioRol : BaseEntity
{
    public int UsuarioId { get; private set; }
    public User Usuario { get; private set; } = null!;

    public int RolId { get; private set; }
    public Role Rol { get; private set; } = null!;

    private UsuarioRol()
    {
    }

    public UsuarioRol(int usuarioId, int rolId)
    {
        UsuarioId = usuarioId;
        RolId = rolId;
    }
}
