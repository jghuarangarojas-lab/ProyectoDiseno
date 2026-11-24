using Auth.Domain.Common;
using Auth.Domain.Exceptions;

namespace Auth.Domain.Entities;

public class Permiso : BaseEntity
{
    public string CodigoPermiso { get; private set; } = string.Empty;
    public string Modulo { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;

    public ICollection<RolPermiso> RolPermisos { get; private set; } = new List<RolPermiso>();

    private Permiso()
    {
    }

    public Permiso(string codigoPermiso, string modulo, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(codigoPermiso) || string.IsNullOrWhiteSpace(modulo))
        {
            throw new DomainException("El código de permiso y el módulo son obligatorios.");
        }

        CodigoPermiso = codigoPermiso.Trim().ToLowerInvariant();
        Modulo = modulo.Trim().ToLowerInvariant();
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? codigoPermiso.Trim() : descripcion.Trim();
    }
}
