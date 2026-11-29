using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Persistence;

public static class DbInitializer
{
    private sealed record SeedUser(string Username, string Email, string Password, string Role, string NombreCompleto);

    private const string StandardPassword = "Lurin2026*";

    // Usuarios legacy se conservan para no romper credenciales ya documentadas.
    private static readonly SeedUser[] LegacyUsers =
    {
        new("admin@JLADMIN", "admin@jardinerialurin.pe", "Admin123!", Role.Names.Admin, "Administrador General"),
        new("jbotanist@JLBOTANIST", "botanico@jardinerialurin.pe", "Botanico123!", Role.Names.Botanist, "Botánico de invernaderos"),
        new("lgardener@JLGARDENER", "jardinero@jardinerialurin.pe", "Jardinero123!", Role.Names.Gardener, "Jardinero de campo"),
        new("ccashier@JLCASHIER", "cajero@jardinerialurin.pe", "Cajero123!", Role.Names.Cashier, "Cajero POS"),
        new("wwarehouse@JLWAREHOUSE", "almacen@jardinerialurin.pe", "Almacen123!", Role.Names.Warehouse, "Almacenero"),
        new("ddelivery@JLDELIVERY", "reparto@jardinerialurin.pe", "Reparto123!", Role.Names.Delivery, "Repartidor")
    };

    // 5 usuarios canónicos del contrato actual, todos con la contraseña estándar.
    private static readonly SeedUser[] StandardUsers =
    {
        new("admin", "admin@lurin.test", StandardPassword, Role.Names.Admin, "Administrador General"),
        new("cashier", "cashier@lurin.test", StandardPassword, Role.Names.Cashier, "Cajero POS"),
        new("botanist", "botanist@lurin.test", StandardPassword, Role.Names.Botanist, "Botánico / Invernadero"),
        new("gardener", "gardener@lurin.test", StandardPassword, Role.Names.Gardener, "Jardinero Técnico"),
        new("driver", "driver@lurin.test", StandardPassword, Role.Names.Driver, "Repartidor Logístico")
    };

    private static readonly string[] Modules =
    {
        "pos", "inventory", "iot", "irrigation", "services", "delivery", "auth"
    };

    private static readonly Dictionary<string, string[]> RolePermissionPattern = new(StringComparer.OrdinalIgnoreCase)
    {
        [Role.Names.Admin] = Modules.SelectMany(module => new[] { $"{module}.read", $"{module}.write" }).ToArray(),
        [Role.Names.Cashier] = new[] { "pos.read", "pos.write", "inventory.read" },
        [Role.Names.Botanist] = new[] { "inventory.read", "inventory.write", "iot.read", "iot.write", "irrigation.read", "irrigation.write" },
        [Role.Names.Gardener] = new[] { "inventory.read", "irrigation.read", "services.read" },
        [Role.Names.Driver] = new[] { "delivery.read", "delivery.write" },
        [Role.Names.Warehouse] = new[] { "inventory.read", "inventory.write", "delivery.read" },
        [Role.Names.Delivery] = new[] { "delivery.read", "delivery.write" }
    };

    public static async Task SeedAsync(AuthDbContext context)
    {
        await SeedRolesAsync(context);
        await SeedPermissionsAsync(context);
        await SeedUsersAsync(context);
        await SeedUserRolesAsync(context);
    }

    private static async Task SeedRolesAsync(AuthDbContext context)
    {
        var existingCodes = await context.Roles.Select(role => role.Name).ToListAsync();

        foreach (var code in Role.Names.All)
        {
            if (existingCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            context.Roles.Add(new Role(
                code,
                Role.Names.GetDisplayName(code),
                Role.Names.GetDescription(code)));
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedPermissionsAsync(AuthDbContext context)
    {
        var permissions = await context.Permisos.ToListAsync();
        var roles = await context.Roles.ToListAsync();
        var existingLinks = await context.RolPermisos
            .Select(link => new { link.RolId, link.PermisoId })
            .ToListAsync();

        foreach (var module in Modules)
        {
            foreach (var (code, descripcion) in new[]
                     {
                         ($"{module}.read", $"Consulta de {module}"),
                         ($"{module}.write", $"Escritura y operaciones de {module}")
                     })
            {
                if (permissions.All(permission => permission.CodigoPermiso != code))
                {
                    var created = new Permiso(code, module, descripcion);
                    context.Permisos.Add(created);
                    permissions.Add(created);
                }
            }
        }

        await context.SaveChangesAsync();

        // La matriz es configurable desde la UI: sembrar sólo una vez evita que un
        // permiso desmarcado deliberadamente reaparezca en cada reinicio.
        if (existingLinks.Count > 0)
        {
            return;
        }

        foreach (var role in roles)
        {
            if (!RolePermissionPattern.TryGetValue(role.Name, out var codes))
            {
                continue;
            }

            foreach (var code in codes)
            {
                var permission = permissions.FirstOrDefault(item => item.CodigoPermiso == code);
                if (permission is null)
                {
                    continue;
                }

                var linked = existingLinks.Any(link => link.RolId == role.Id && link.PermisoId == permission.Id);
                if (linked)
                {
                    continue;
                }

                context.RolPermisos.Add(new RolPermiso(role.Id, permission.Id));
                existingLinks.Add(new { RolId = role.Id, PermisoId = permission.Id });
            }
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedUsersAsync(AuthDbContext context)
    {
        var existingUsernames = await context.Users.Select(user => user.Username).ToListAsync();
        var roles = await context.Roles.ToListAsync();

        foreach (var seed in LegacyUsers.Concat(StandardUsers))
        {
            if (existingUsernames.Contains(seed.Username, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var role = roles.FirstOrDefault(item => item.Name == seed.Role);
            if (role is null)
            {
                continue;
            }

            var user = User.Create(
                seed.Username,
                BCrypt.Net.BCrypt.HashPassword(seed.Password),
                seed.Email,
                seed.Role,
                seed.NombreCompleto);

            user.AssignRole(role);
            context.Users.Add(user);
            existingUsernames.Add(seed.Username);
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedUserRolesAsync(AuthDbContext context)
    {
        var users = await context.Users.Select(user => new { user.Id, user.RoleId }).ToListAsync();
        var existingLinks = await context.UsuarioRoles
            .Select(link => new { link.UsuarioId, link.RolId })
            .ToListAsync();

        foreach (var user in users)
        {
            if (existingLinks.Any(link => link.UsuarioId == user.Id && link.RolId == user.RoleId))
            {
                continue;
            }

            context.UsuarioRoles.Add(new UsuarioRol(user.Id, user.RoleId));
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }
}
