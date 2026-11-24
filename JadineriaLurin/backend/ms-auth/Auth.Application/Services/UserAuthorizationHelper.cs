using Auth.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Auth.Application.Services;

internal static class UserAuthorizationHelper
{
    public static async Task<(List<string> Roles, List<string> Permissions)> GetAuthorizationAsync(
        IAuthDbContext dbContext,
        int userId,
        int legacyRoleId,
        CancellationToken cancellationToken)
    {
        var roleLinks = await dbContext.UsuarioRoles
            .AsNoTracking()
            .Where(link => link.UsuarioId == userId)
            .Select(link => new { link.RolId, link.Rol.Name })
            .ToListAsync(cancellationToken);

        if (roleLinks.Count == 0 && legacyRoleId > 0)
        {
            var legacyRole = await dbContext.Roles
                .AsNoTracking()
                .Where(role => role.Id == legacyRoleId)
                .Select(role => new { RolId = role.Id, role.Name })
                .FirstOrDefaultAsync(cancellationToken);

            if (legacyRole is not null)
            {
                roleLinks.Add(legacyRole);
            }
        }

        var roleIds = roleLinks.Select(link => link.RolId).Distinct().ToList();
        var permissions = new List<string>();

        if (roleIds.Count > 0)
        {
            permissions = await dbContext.RolPermisos
                .AsNoTracking()
                .Where(link => roleIds.Contains(link.RolId))
                .Select(link => link.Permiso.CodigoPermiso)
                .Distinct()
                .OrderBy(code => code)
                .ToListAsync(cancellationToken);
        }

        return (
            roleLinks.Select(link => link.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            permissions);
    }
}
