using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infrastructure.Persistence.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).IsRequired().HasMaxLength(30);
        builder.Property(r => r.Codigo).IsRequired().HasMaxLength(30);
        builder.Property(r => r.Nombre).IsRequired().HasMaxLength(100);
        builder.Property(r => r.Descripcion).IsRequired().HasMaxLength(250);
        builder.HasIndex(r => r.Name).IsUnique();
        builder.HasIndex(r => r.Codigo).IsUnique();
    }
}
