using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infrastructure.Persistence.Configurations;

public class PermisoConfiguration : IEntityTypeConfiguration<Permiso>
{
    public void Configure(EntityTypeBuilder<Permiso> builder)
    {
        builder.ToTable("permisos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.CodigoPermiso).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Modulo).IsRequired().HasMaxLength(40);
        builder.Property(p => p.Descripcion).IsRequired().HasMaxLength(200);
        builder.HasIndex(p => p.CodigoPermiso).IsUnique();
        builder.HasIndex(p => p.Modulo);
    }
}

public class UsuarioRolConfiguration : IEntityTypeConfiguration<UsuarioRol>
{
    public void Configure(EntityTypeBuilder<UsuarioRol> builder)
    {
        builder.ToTable("usuario_roles");
        builder.HasKey(ur => ur.Id);
        builder.HasIndex(ur => new { ur.UsuarioId, ur.RolId }).IsUnique();

        builder.HasOne(ur => ur.Usuario)
            .WithMany(u => u.UsuarioRoles)
            .HasForeignKey(ur => ur.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Rol)
            .WithMany(r => r.UsuarioRoles)
            .HasForeignKey(ur => ur.RolId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UsuarioPermisoConfiguration : IEntityTypeConfiguration<UsuarioPermiso>
{
    public void Configure(EntityTypeBuilder<UsuarioPermiso> builder)
    {
        builder.ToTable("usuario_permisos");
        builder.HasKey(up => up.Id);
        builder.HasIndex(up => new { up.UsuarioId, up.PermisoId }).IsUnique();
        builder.Property(up => up.Tipo).HasConversion<string>().HasMaxLength(10).IsRequired();

        builder.HasOne(up => up.Usuario)
            .WithMany(u => u.UsuarioPermisos)
            .HasForeignKey(up => up.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(up => up.Permiso)
            .WithMany()
            .HasForeignKey(up => up.PermisoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RolPermisoConfiguration : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> builder)
    {
        builder.ToTable("rol_permisos");
        builder.HasKey(rp => rp.Id);
        builder.HasIndex(rp => new { rp.RolId, rp.PermisoId }).IsUnique();

        builder.HasOne(rp => rp.Rol)
            .WithMany(r => r.RolPermisos)
            .HasForeignKey(rp => rp.RolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rp => rp.Permiso)
            .WithMany(p => p.RolPermisos)
            .HasForeignKey(rp => rp.PermisoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SesionAuditoriaConfiguration : IEntityTypeConfiguration<SesionAuditoria>
{
    public void Configure(EntityTypeBuilder<SesionAuditoria> builder)
    {
        builder.ToTable("sesiones_auditoria");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.UsernameIntentado).IsRequired().HasMaxLength(100);
        builder.Property(s => s.DireccionIp).IsRequired().HasMaxLength(45);
        builder.Property(s => s.UserAgent).IsRequired().HasMaxLength(500);
        builder.Property(s => s.TokenJwtId).HasMaxLength(100);
        builder.Property(s => s.MotivoFallo).HasMaxLength(300);
        builder.Property(s => s.FechaInicio).IsRequired();

        builder.HasIndex(s => s.FechaInicio);
        builder.HasIndex(s => s.UsuarioId);
        builder.HasIndex(s => s.TokenJwtId);

        builder.HasOne(s => s.Usuario)
            .WithMany(u => u.SesionesAuditoria)
            .HasForeignKey(s => s.UsuarioId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
