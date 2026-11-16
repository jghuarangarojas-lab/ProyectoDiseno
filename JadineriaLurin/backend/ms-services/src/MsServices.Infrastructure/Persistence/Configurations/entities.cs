using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;

namespace MsServices.Infrastructure.Persistence.Configurations;

public sealed class ServicioCatalogoConfiguration : IEntityTypeConfiguration<ServicioCatalogo>
{
    public void Configure(EntityTypeBuilder<ServicioCatalogo> builder)
    {
        builder.ToTable("servicios_catalogo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Descripcion).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.Categoria).HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(x => x.PrecioReferencial).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.ImagenUrl).HasMaxLength(500);
        builder.Property(x => x.Activo).IsRequired();

        builder.HasIndex(x => x.Categoria);
        builder.HasIndex(x => x.Activo);
    }
}

public sealed class ProyectoPaisajismoConfiguration : IEntityTypeConfiguration<ProyectoPaisajismo>
{
    public void Configure(EntityTypeBuilder<ProyectoPaisajismo> builder)
    {
        builder.ToTable("proyectos_paisajismo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CodigoProyecto).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ClienteId).IsRequired();
        builder.Property(x => x.ServicioCatalogoId).IsRequired();
        builder.Property(x => x.NombreProyecto).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DescripcionRequerimiento).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.DescripcionTecnica).HasMaxLength(4000);
        builder.Property(x => x.DireccionObra).HasMaxLength(300).IsRequired();
        builder.Property(x => x.PresupuestoTotal).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.Estado).HasMaxLength(40).HasConversion<string>().IsRequired();
        builder.Property(x => x.FechaCreacion).IsRequired();
        builder.Property(x => x.FechaActualizacion).IsRequired();
        builder.Property(x => x.ComentariosCliente).HasMaxLength(2000);

        builder.HasIndex(x => x.CodigoProyecto).IsUnique();
        builder.HasIndex(x => x.ClienteId);
        builder.HasIndex(x => x.Estado);

        builder.HasOne(x => x.ServicioCatalogo)
            .WithMany()
            .HasForeignKey(x => x.ServicioCatalogoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.ArchivosTecnicos)
            .WithOne(x => x.Proyecto)
            .HasForeignKey(x => x.ProyectoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Cuotas)
            .WithOne(x => x.Proyecto)
            .HasForeignKey(x => x.ProyectoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Contrato)
            .WithOne(x => x.Proyecto)
            .HasForeignKey<Contrato>(x => x.ProyectoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ArchivoTecnicoConfiguration : IEntityTypeConfiguration<ArchivoTecnico>
{
    public void Configure(EntityTypeBuilder<ArchivoTecnico> builder)
    {
        builder.ToTable("archivos_tecnicos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProyectoId).IsRequired();
        builder.Property(x => x.NombreArchivo).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TipoArchivo).HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(x => x.UrlArchivo).HasMaxLength(600).IsRequired();
        builder.Property(x => x.Version).HasMaxLength(40).IsRequired();
        builder.Property(x => x.FechaSubida).IsRequired();

        builder.HasIndex(x => new { x.ProyectoId, x.TipoArchivo });
    }
}

public sealed class CuotaPagoConfiguration : IEntityTypeConfiguration<CuotaPago>
{
    public void Configure(EntityTypeBuilder<CuotaPago> builder)
    {
        builder.ToTable("cuotas_pago");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProyectoId).IsRequired();
        builder.Property(x => x.NumeroCuota).IsRequired();
        builder.Property(x => x.Concepto).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Monto).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.FechaVencimiento).IsRequired();
        builder.Property(x => x.EstadoPago).HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(x => x.FechaPago);

        builder.HasIndex(x => new { x.ProyectoId, x.NumeroCuota });
    }
}

public sealed class ContratoConfiguration : IEntityTypeConfiguration<Contrato>
{
    public void Configure(EntityTypeBuilder<Contrato> builder)
    {
        builder.ToTable("contratos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProyectoId).IsRequired();
        builder.Property(x => x.FechaFirma).IsRequired();
        builder.Property(x => x.FirmaClienteBase64).HasColumnType("text").IsRequired();
        builder.Property(x => x.IpCliente).HasMaxLength(80).IsRequired();
        builder.Property(x => x.CoordenadasGps).HasMaxLength(100);
        builder.Property(x => x.HashSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.PdfUrl).HasMaxLength(600).IsRequired();
        builder.Property(x => x.FirmadoPor).HasMaxLength(200);

        builder.HasIndex(x => x.HashSha256);
    }
}

public sealed class CitaMantenimientoConfiguration : IEntityTypeConfiguration<CitaMantenimiento>
{
    public void Configure(EntityTypeBuilder<CitaMantenimiento> builder)
    {
        builder.ToTable("citas_mantenimiento");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ClienteId).IsRequired();
        builder.Property(x => x.ProyectoId);
        builder.Property(x => x.JardineroId).IsRequired();
        builder.Property(x => x.TipoServicio).HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(x => x.FechaInicio).IsRequired();
        builder.Property(x => x.FechaFin).IsRequired();
        builder.Property(x => x.Direccion).HasMaxLength(300).IsRequired();
        builder.Property(x => x.EstadoPago).HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(x => x.EstadoCita).HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(x => x.NotasCampo).HasMaxLength(2000);
        builder.Property(x => x.FechaCreacion).IsRequired();
        builder.Property(x => x.FechaActualizacion).IsRequired();

        builder.HasIndex(x => new { x.JardineroId, x.FechaInicio, x.FechaFin });
        builder.HasIndex(x => new { x.FechaInicio, x.FechaFin });
        builder.HasIndex(x => x.EstadoPago);
        builder.HasIndex(x => x.EstadoCita);
        builder.HasIndex(x => x.ClienteId);
    }
}
