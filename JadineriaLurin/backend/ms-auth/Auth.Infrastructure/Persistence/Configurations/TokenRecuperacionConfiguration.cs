using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infrastructure.Persistence.Configurations;

public class TokenRecuperacionConfiguration : IEntityTypeConfiguration<TokenRecuperacion>
{
    public void Configure(EntityTypeBuilder<TokenRecuperacion> builder)
    {
        builder.ToTable("tokens_recuperacion");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UsuarioId).HasColumnName("usuario_id").IsRequired();
        builder.Property(t => t.TokenHash)
            .HasColumnName("token_hash")
            .IsRequired()
            .HasMaxLength(64);
        builder.Property(t => t.FechaExpiracion)
            .HasColumnName("fecha_expiracion")
            .IsRequired();
        builder.Property(t => t.Usado)
            .HasColumnName("usado")
            .IsRequired()
            .HasDefaultValue(false);
        builder.Property(t => t.IpSolicitud)
            .HasColumnName("ip_solicitud")
            .HasMaxLength(45);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.UsuarioId);

        // Un usuario tiene 0..* tokens; cada token pertenece a exactamente 1 usuario.
        builder.HasOne(t => t.Usuario)
            .WithMany(u => u.TokensRecuperacion)
            .HasForeignKey(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
