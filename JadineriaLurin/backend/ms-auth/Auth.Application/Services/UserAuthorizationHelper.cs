using Auth.Application.Common.Interfaces;
using Auth.Domain.Enums;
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
        var rolePermissions = new List<string>();

        if (roleIds.Count > 0)
        {
            rolePermissions = await dbContext.RolPermisos
                .AsNoTracking()
                .Where(link => roleIds.Contains(link.RolId))
                .Select(link => link.Permiso.CodigoPermiso)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        var overrides = await GetOverridesAsync(dbContext, userId, cancellationToken);
        var denied = overrides
            .Where(item => item.Tipo == PermisoOverride.Deny)
            .Select(item => item.CodigoPermiso.ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var granted = overrides
            .Where(item => item.Tipo == PermisoOverride.Grant)
            .Select(item => item.CodigoPermiso.ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var permissions = rolePermissions
            .Where(code => !denied.Contains(code))
            .Concat(granted)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code)
            .ToList();

        return (
            roleLinks.Select(link => link.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            permissions);
    }

    public static async Task<List<PermissionOverrideRecord>> GetOverridesAsync(
        IAuthDbContext dbContext,
        int userId,
        CancellationToken cancellationToken)
    {
        var overrides = await dbContext.UsuarioPermisos
            .AsNoTracking()
            .Where(item => item.UsuarioId == userId)
            .Select(item => new PermissionOverrideRecord(
                item.Permiso.PublicId,
                item.Permiso.CodigoPermiso,
                item.Permiso.Modulo,
                item.Permiso.Descripcion,
                item.Tipo))
            .ToListAsync(cancellationToken);

        return overrides.OrderBy(item => item.CodigoPermiso).ToList();
    }

    internal sealed record PermissionOverrideRecord(
        Guid PermisoId,
        string CodigoPermiso,
        string Modulo,
        string Descripcion,
        PermisoOverride Tipo);
}
