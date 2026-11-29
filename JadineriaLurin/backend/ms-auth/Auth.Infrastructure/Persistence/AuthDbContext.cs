using Auth.Application.Common.Interfaces;
using Auth.Domain.Common;
using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Persistence;

public class AuthDbContext : DbContext, IAuthDbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();
    public DbSet<UsuarioPermiso> UsuarioPermisos => Set<UsuarioPermiso>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<SesionAuditoria> SesionesAuditoria => Set<SesionAuditoria>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<TokenRecuperacion> TokensRecuperacion => Set<TokenRecuperacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("auth");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuthDbContext).Assembly);

        // Convención compartida para todas las entidades: id público único y alias CreatedAt no persistido.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(type => typeof(BaseEntity).IsAssignableFrom(type.ClrType))
                     .ToList())
        {
            var entity = modelBuilder.Entity(entityType.ClrType);
            entity.Ignore(nameof(BaseEntity.CreatedAt));
            entity.Property(nameof(BaseEntity.PublicId)).IsRequired();
            entity.HasIndex(nameof(BaseEntity.PublicId)).IsUnique();
        }
    }
}
