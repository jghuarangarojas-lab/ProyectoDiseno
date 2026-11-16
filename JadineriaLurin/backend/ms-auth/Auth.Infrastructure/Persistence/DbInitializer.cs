using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Persistence;

public static class DbInitializer
{
    private sealed record SeedUser(string Username, string Email, string Password, string Role);

    private static readonly SeedUser[] DemoUsers =
    {
        new("admin@JLADMIN", "admin@jardinerialurin.pe", "Admin123!", Role.Names.Admin),
        new("jbotanist@JLBOTANIST", "botanico@jardinerialurin.pe", "Botanico123!", Role.Names.Botanist),
        new("lgardener@JLGARDENER", "jardinero@jardinerialurin.pe", "Jardinero123!", Role.Names.Gardener),
        new("ccashier@JLCASHIER", "cajero@jardinerialurin.pe", "Cajero123!", Role.Names.Cashier),
        new("wwarehouse@JLWAREHOUSE", "almacen@jardinerialurin.pe", "Almacen123!", Role.Names.Warehouse),
        new("ddelivery@JLDELIVERY", "reparto@jardinerialurin.pe", "Reparto123!", Role.Names.Delivery)
    };

    public static async Task SeedAsync(AuthDbContext context)
    {
        // 1. Asegurar todos los roles (idempotente ante catálogos parciales).
        var existingRoles = await context.Roles
            .Select(role => role.Name)
            .ToListAsync();

        foreach (var name in Role.Names.All)
        {
            if (!existingRoles.Contains(name))
            {
                context.Roles.Add(new Role(name));
            }
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }

        // 2. Asegurar un usuario demo por cada rol, sin duplicar los existentes.
        var existingUsernames = await context.Users
            .Select(user => user.Username)
            .ToListAsync();

        foreach (var seed in DemoUsers)
        {
            if (existingUsernames.Contains(seed.Username, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var role = await context.Roles.SingleAsync(r => r.Name == seed.Role);

            var user = User.Create(
                seed.Username,
                BCrypt.Net.BCrypt.HashPassword(seed.Password),
                seed.Email,
                seed.Role);

            user.AssignRole(role);
            context.Users.Add(user);
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }
}
