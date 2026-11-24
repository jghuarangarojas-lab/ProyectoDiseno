using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;

namespace MsDelivery.Infrastructure.Persistence.Configurations;

public sealed class VehiculoConfiguration : IEntityTypeConfiguration<Vehiculo>
{
    public void Configure(EntityTypeBuilder<Vehiculo> builder)
    {
        builder.ToTable("vehiculos");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("id");
        builder.Property(v => v.Placa).HasColumnName("placa").HasMaxLength(20).IsRequired();
        builder.HasIndex(v => v.Placa).IsUnique();
        builder.Property(v => v.MarcaModelo).HasColumnName("marca_modelo").HasMaxLength(120).IsRequired();
        builder.Property(v => v.CapacidadKg).HasColumnName("capacidad_kg").HasColumnType("numeric(12,3)").IsRequired();
        builder.Property(v => v.CapacidadVolumenM3).HasColumnName("capacidad_volumen_m3").HasColumnType("numeric(12,3)").IsRequired();
        builder.Property(v => v.Estado)
            .HasColumnName("estado")
            .HasMaxLength(30)
            .IsRequired()
            .HasConversion(
                estado => estado.ToCode(),
                code => EstadoVehiculoExtensions.FromCode(code));
        builder.Property(v => v.Activo).HasColumnName("activo").IsRequired();
    }
}

public sealed class RutaDespachoConfiguration : IEntityTypeConfiguration<RutaDespacho>
{
    public void Configure(EntityTypeBuilder<RutaDespacho> builder)
    {
        builder.ToTable("rutas_despacho");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.CodigoRuta).HasColumnName("codigo_ruta").HasMaxLength(40).IsRequired();
        builder.HasIndex(r => r.CodigoRuta).IsUnique();
        builder.Property(r => r.VehiculoId).HasColumnName("vehiculo_id").IsRequired();
        builder.Property(r => r.RepartidorId).HasColumnName("repartidor_id").IsRequired();
        builder.Property(r => r.FechaDespacho).HasColumnName("fecha_despacho").IsRequired();
        builder.Property(r => r.ZonaDestino).HasColumnName("zona_destino").HasMaxLength(120).IsRequired();
        builder.Property(r => r.PesoTotalAsignadoKg).HasColumnName("peso_total_asignado_kg").HasColumnType("numeric(12,3)").IsRequired();
        builder.Property(r => r.VolumenTotalAsignadoM3).HasColumnName("volumen_total_asignado_m3").HasColumnType("numeric(12,3)").IsRequired();
        builder.Property(r => r.EstadoRuta)
            .HasColumnName("estado_ruta")
            .HasMaxLength(30)
            .IsRequired()
            .HasConversion(
                estado => estado.ToCode(),
                code => EstadoRutaExtensions.FromCode(code));

        builder.HasIndex(r => r.FechaDespacho);
        builder.HasIndex(r => r.RepartidorId);
        builder.HasIndex(r => r.EstadoRuta);

        builder.HasOne(r => r.Vehiculo)
            .WithMany(v => v.Rutas)
            .HasForeignKey(r => r.VehiculoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class OrdenDespachoConfiguration : IEntityTypeConfiguration<OrdenDespacho>
{
    public void Configure(EntityTypeBuilder<OrdenDespacho> builder)
    {
        builder.ToTable("ordenes_despacho");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnName("id");
        builder.Property(o => o.RutaDespachoId).HasColumnName("ruta_despacho_id");
        builder.Property(o => o.VentaId).HasColumnName("venta_id").IsRequired();
        builder.HasIndex(o => o.VentaId).IsUnique();
        builder.Property(o => o.ProyectoId).HasColumnName("proyecto_id");
        builder.Property(o => o.ClienteNombre).HasColumnName("cliente_nombre").HasMaxLength(150).IsRequired();
        builder.Property(o => o.ClienteTelefono).HasColumnName("cliente_telefono").HasMaxLength(30).IsRequired();
        builder.Property(o => o.DireccionEntrega).HasColumnName("direccion_entrega").HasMaxLength(300).IsRequired();
        builder.Property(o => o.Distrito).HasColumnName("distrito").HasMaxLength(80).IsRequired();
        builder.Property(o => o.ReferenciaUbicacion).HasColumnName("referencia_ubicacion").HasMaxLength(300);
        builder.Property(o => o.NotasEspeciales).HasColumnName("notas_especiales").HasMaxLength(500);
        builder.Property(o => o.PesoKg).HasColumnName("peso_kg").HasColumnType("numeric(12,3)").IsRequired();
        builder.Property(o => o.VolumenM3).HasColumnName("volumen_m3").HasColumnType("numeric(12,3)").IsRequired();
        builder.Property(o => o.OrdenSecuencia).HasColumnName("orden_secuencia").IsRequired();
        builder.Property(o => o.Estado)
            .HasColumnName("estado")
            .HasMaxLength(30)
            .IsRequired()
            .HasConversion(
                estado => estado.ToCode(),
                code => EstadoOrdenDespachoExtensions.FromCode(code));
        builder.Property(o => o.MotivoFallo).HasColumnName("motivo_fallo").HasMaxLength(500);
        builder.Property(o => o.FotoIncidenciaUrl).HasColumnName("foto_incidencia_url").HasMaxLength(1000);

        builder.HasIndex(o => o.Estado);
        builder.HasIndex(o => o.Distrito);
        builder.HasIndex(o => new { o.RutaDespachoId, o.OrdenSecuencia });

        builder.HasOne(o => o.RutaDespacho)
            .WithMany(r => r.Ordenes)
            .HasForeignKey(o => o.RutaDespachoId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class PruebaEntregaConfiguration : IEntityTypeConfiguration<PruebaEntrega>
{
    public void Configure(EntityTypeBuilder<PruebaEntrega> builder)
    {
        builder.ToTable("pruebas_entrega");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.OrdenDespachoId).HasColumnName("orden_despacho_id").IsRequired();
        builder.Property(p => p.FirmaClienteBase64).HasColumnName("firma_cliente_base64").IsRequired();
        builder.Property(p => p.FotoEvidenciaUrl).HasColumnName("foto_evidencia_url").HasMaxLength(1000).IsRequired();
        builder.Property(p => p.Latitud).HasColumnName("latitud").IsRequired();
        builder.Property(p => p.Longitud).HasColumnName("longitud").IsRequired();
        builder.Property(p => p.FechaEntrega).HasColumnName("fecha_entrega").IsRequired();
        builder.Property(p => p.ConstanciaPdfUrl).HasColumnName("constancia_pdf_url").HasMaxLength(1000).IsRequired();
        builder.Property(p => p.Observaciones).HasColumnName("observaciones").HasMaxLength(500);

        builder.HasIndex(p => p.OrdenDespachoId).IsUnique();

        builder.HasOne(p => p.OrdenDespacho)
            .WithOne(o => o.PruebaEntrega)
            .HasForeignKey<PruebaEntrega>(p => p.OrdenDespachoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
