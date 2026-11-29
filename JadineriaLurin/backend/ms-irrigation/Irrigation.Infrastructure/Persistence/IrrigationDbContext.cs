using Irrigation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Irrigation.Infrastructure.Persistence;

public class IrrigationDbContext : DbContext
{
    public IrrigationDbContext(DbContextOptions<IrrigationDbContext> options)
        : base(options)
    {
    }

    public DbSet<IrrigationAction> IrrigationActions => Set<IrrigationAction>();
    public DbSet<ConfiguracionBomba> ConfiguracionesBomba => Set<ConfiguracionBomba>();
    public DbSet<SectorRiego> SectoresRiego => Set<SectorRiego>();
    public DbSet<OrdenRiego> OrdenesRiego => Set<OrdenRiego>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("irrigation");

        var irrigationAction = modelBuilder.Entity<IrrigationAction>();

        irrigationAction.ToTable("irrigation_actions");
        irrigationAction.HasKey(action => action.Id)
            .HasName("pk_irrigation_actions");

        irrigationAction.Property(action => action.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        irrigationAction.Property(action => action.DeviceId)
            .HasColumnName("device_id")
            .HasMaxLength(64)
            .IsRequired();

        irrigationAction.Property(action => action.SectorArea)
            .HasColumnName("sector_area")
            .HasMaxLength(32)
            .IsRequired();

        irrigationAction.Property(action => action.TriggerType)
            .HasColumnName("trigger_type")
            .HasMaxLength(16)
            .IsRequired()
            .HasConversion<string>();

        irrigationAction.Property(action => action.RequestedDurationSeconds)
            .HasColumnName("requested_duration_seconds")
            .IsRequired();

        irrigationAction.Property(action => action.MaxPumpDurationSeconds)
            .HasColumnName("max_pump_duration_seconds")
            .IsRequired();

        irrigationAction.Property(action => action.ActualDurationSeconds)
            .HasColumnName("actual_duration_seconds");

        irrigationAction.Property(action => action.Status)
            .HasColumnName("status")
            .HasMaxLength(16)
            .IsRequired()
            .HasConversion<string>();

        irrigationAction.Property(action => action.CancellationReason)
            .HasColumnName("cancellation_reason")
            .HasMaxLength(256);

        irrigationAction.Property(action => action.FailureReason)
            .HasColumnName("failure_reason")
            .HasMaxLength(256);

        irrigationAction.Property(action => action.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        irrigationAction.Property(action => action.StartedAtUtc)
            .HasColumnName("started_at_utc");

        irrigationAction.Property(action => action.FinishedAtUtc)
            .HasColumnName("finished_at_utc");

        irrigationAction.Property(action => action.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .IsRequired();

        irrigationAction.HasIndex(action => action.DeviceId)
            .HasDatabaseName("ix_irrigation_actions_device_id");

        irrigationAction.HasIndex(action => action.Status)
            .HasDatabaseName("ix_irrigation_actions_status");

        irrigationAction.HasIndex(action => action.CreatedAtUtc)
            .HasDatabaseName("ix_irrigation_actions_created_at_utc");

        irrigationAction.HasIndex(action => new { action.DeviceId, action.Status })
            .HasDatabaseName("ix_irrigation_actions_device_id_status");

        ConfigurePump(modelBuilder);
        ConfigureSectors(modelBuilder);
        ConfigureOrders(modelBuilder);
    }

    private static void ConfigurePump(ModelBuilder modelBuilder)
    {
        var pump = modelBuilder.Entity<ConfiguracionBomba>();
        pump.ToTable("pump_config");
        pump.HasKey(config => config.Id).HasName("pk_pump_config");
        pump.Property(config => config.Id).HasColumnName("id");
        pump.Property(config => config.NombreBomba).HasColumnName("nombre_bomba").HasMaxLength(128).IsRequired();
        pump.Property(config => config.MaxValvulasSimultaneas).HasColumnName("max_valvulas_simultaneas").IsRequired();
        pump.Property(config => config.TiempoEnfriamientoMinutos).HasColumnName("tiempo_enfriamiento_minutos").IsRequired();
        pump.Property(config => config.MaxDuracionContinuaSegundos).HasColumnName("max_duracion_continua_segundos").IsRequired();
        pump.Property(config => config.TimeoutAckSegundos).HasColumnName("timeout_ack_segundos").IsRequired();
        pump.Property(config => config.EstadoBomba).HasColumnName("estado_bomba").HasMaxLength(32).IsRequired().HasConversion<string>();
        pump.Property(config => config.UltimoApagado).HasColumnName("ultimo_apagado");
    }

    private static void ConfigureSectors(ModelBuilder modelBuilder)
    {
        var sector = modelBuilder.Entity<SectorRiego>();
        sector.ToTable("sectores_riego");
        sector.HasKey(entity => entity.Id).HasName("pk_sectores_riego");
        sector.Property(entity => entity.Id).HasColumnName("id");
        sector.Property(entity => entity.CodigoSector).HasColumnName("codigo_sector").HasMaxLength(32).IsRequired();
        sector.Property(entity => entity.NombreSector).HasColumnName("nombre_sector").HasMaxLength(128).IsRequired();
        sector.Property(entity => entity.DuracionDefectoSegundos).HasColumnName("duracion_defecto_segundos").IsRequired();
        sector.Property(entity => entity.Estado).HasColumnName("estado").HasMaxLength(32).IsRequired().HasConversion<string>();
        sector.Property(entity => entity.FechaInicioRiegoActual).HasColumnName("fecha_inicio_riego_actual");
        sector.Property(entity => entity.FechaFinProgramadaActual).HasColumnName("fecha_fin_programada_actual");
        sector.Property(entity => entity.DuracionSolicitadaActualSegundos).HasColumnName("duracion_solicitada_actual_segundos").IsRequired();
        sector.Property(entity => entity.FechaUltimaDetencionManualUtc).HasColumnName("fecha_ultima_detencion_manual_utc");
        sector.HasIndex(entity => entity.CodigoSector).HasDatabaseName("ux_sectores_riego_codigo").IsUnique();
        sector.HasIndex(entity => entity.Estado).HasDatabaseName("ix_sectores_riego_estado");
    }

    private static void ConfigureOrders(ModelBuilder modelBuilder)
    {
        var orden = modelBuilder.Entity<OrdenRiego>();
        orden.ToTable("ordenes_riego");
        orden.HasKey(entity => entity.Id).HasName("pk_ordenes_riego");
        orden.Property(entity => entity.Id).HasColumnName("id");
        orden.Property(entity => entity.SectorId).HasColumnName("sector_id").IsRequired();
        orden.Property(entity => entity.CodigoSector).HasColumnName("codigo_sector").HasMaxLength(32).IsRequired();
        orden.Property(entity => entity.Origen).HasColumnName("origen").HasMaxLength(32).IsRequired().HasConversion<string>();
        orden.Property(entity => entity.UsuarioId).HasColumnName("usuario_id");
        orden.Property(entity => entity.HumedadInicial).HasColumnName("humedad_inicial").HasPrecision(6, 2);
        orden.Property(entity => entity.DuracionSolicitadaSegundos).HasColumnName("duracion_solicitada_segundos").IsRequired();
        orden.Property(entity => entity.FechaSolicitud).HasColumnName("fecha_solicitud").IsRequired();
        orden.Property(entity => entity.FechaInicioReal).HasColumnName("fecha_inicio_real");
        orden.Property(entity => entity.FechaFinReal).HasColumnName("fecha_fin_real");
        orden.Property(entity => entity.EstadoOrden).HasColumnName("estado_orden").HasMaxLength(32).IsRequired().HasConversion<string>();
        orden.Property(entity => entity.AckAperturaRecibido).HasColumnName("ack_apertura_recibido").IsRequired();
        orden.Property(entity => entity.AckCierreRecibido).HasColumnName("ack_cierre_recibido").IsRequired();
        orden.Property(entity => entity.MotivoCancelacion).HasColumnName("motivo_cancelacion").HasMaxLength(256);
        orden.Property(entity => entity.SolicitudCierreEnviada).HasColumnName("solicitud_cierre_enviada").IsRequired();
        orden.Property(entity => entity.FechaSolicitudCierre).HasColumnName("fecha_solicitud_cierre");
        orden.Property(entity => entity.FechaUltimoIntentoCierre).HasColumnName("fecha_ultimo_intento_cierre");
        orden.Property(entity => entity.IntentosCierre).HasColumnName("intentos_cierre").IsRequired();
        orden.HasIndex(entity => entity.SectorId).HasDatabaseName("ix_ordenes_riego_sector_id");
        orden.HasIndex(entity => entity.EstadoOrden).HasDatabaseName("ix_ordenes_riego_estado");
        orden.HasIndex(entity => entity.FechaSolicitud).HasDatabaseName("ix_ordenes_riego_fecha_solicitud");
        orden.HasOne<SectorRiego>()
            .WithMany()
            .HasForeignKey(entity => entity.SectorId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ordenes_riego_sector");
    }
}
