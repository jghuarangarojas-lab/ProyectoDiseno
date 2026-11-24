using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Application.Common.Interfaces;

public interface IAuthDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permiso> Permisos { get; }
    DbSet<UsuarioRol> UsuarioRoles { get; }
    DbSet<RolPermiso> RolPermisos { get; }
    DbSet<SesionAuditoria> SesionesAuditoria { get; }
    DbSet<LoginHistory> LoginHistories { get; }
    DbSet<PasswordRecoveryToken> PasswordRecoveryTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
