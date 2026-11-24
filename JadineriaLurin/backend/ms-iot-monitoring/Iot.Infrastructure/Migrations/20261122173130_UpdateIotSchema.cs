using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Iot.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateIotSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "dispositivo_id",
                schema: "iot",
                table: "telemetry_records",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "humedad_aire",
                schema: "iot",
                table: "telemetry_records",
                type: "numeric(6,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "nivel_bateria_porcentaje",
                schema: "iot",
                table: "telemetry_records",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "sector_id",
                schema: "iot",
                table: "telemetry_records",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<double>(
                name: "voltaje_bateria",
                schema: "iot",
                table: "telemetry_records",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<bool>(
                name: "activo",
                schema: "iot",
                table: "iot_devices",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "codigo_sector",
                schema: "iot",
                table: "iot_devices",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "estado_conexion",
                schema: "iot",
                table: "iot_devices",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Desconectado");

            migrationBuilder.AddColumn<Guid>(
                name: "id",
                schema: "iot",
                table: "iot_devices",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "ip_local",
                schema: "iot",
                table: "iot_devices",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "sector_id",
                schema: "iot",
                table: "iot_devices",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "voltaje_bateria",
                schema: "iot",
                table: "iot_devices",
                type: "numeric(4,2)",
                nullable: false,
                defaultValue: 0m);

            // Backfill de filas existentes antes de crear el índice único sobre 'id'.
            migrationBuilder.Sql(@"
                UPDATE iot.iot_devices
                SET id = md5(random()::text || clock_timestamp()::text || device_code)::uuid,
                    codigo_sector = current_sector_area,
                    estado_conexion = CASE WHEN status = 'ONLINE' THEN 'EnLinea' ELSE 'Desconectado' END,
                    activo = true;
            ");

            migrationBuilder.CreateTable(
                name: "reglas_umbral_sector",
                schema: "iot",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sector_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_sector = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    umbral_humedad_minima = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    umbral_humedad_maxima = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    temp_alerta_maxima = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    lecturas_consecutivas_bajo_umbral = table.Column<int>(type: "integer", nullable: false),
                    riego_automatico_habilitado = table.Column<bool>(type: "boolean", nullable: false),
                    ultimo_disparo_riego = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_en_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reglas_umbral_sector", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_telemetry_records_sector_id_recorded_at_utc",
                schema: "iot",
                table: "telemetry_records",
                columns: new[] { "sector_id", "recorded_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_iot_devices_codigo_sector",
                schema: "iot",
                table: "iot_devices",
                column: "codigo_sector");

            migrationBuilder.CreateIndex(
                name: "ix_iot_devices_id",
                schema: "iot",
                table: "iot_devices",
                column: "id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reglas_umbral_sector_codigo_sector",
                schema: "iot",
                table: "reglas_umbral_sector",
                column: "codigo_sector");

            migrationBuilder.CreateIndex(
                name: "ix_reglas_umbral_sector_sector_id",
                schema: "iot",
                table: "reglas_umbral_sector",
                column: "sector_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reglas_umbral_sector",
                schema: "iot");

            migrationBuilder.DropIndex(
                name: "ix_telemetry_records_sector_id_recorded_at_utc",
                schema: "iot",
                table: "telemetry_records");

            migrationBuilder.DropIndex(
                name: "ix_iot_devices_codigo_sector",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropIndex(
                name: "ix_iot_devices_id",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "dispositivo_id",
                schema: "iot",
                table: "telemetry_records");

            migrationBuilder.DropColumn(
                name: "humedad_aire",
                schema: "iot",
                table: "telemetry_records");

            migrationBuilder.DropColumn(
                name: "nivel_bateria_porcentaje",
                schema: "iot",
                table: "telemetry_records");

            migrationBuilder.DropColumn(
                name: "sector_id",
                schema: "iot",
                table: "telemetry_records");

            migrationBuilder.DropColumn(
                name: "voltaje_bateria",
                schema: "iot",
                table: "telemetry_records");

            migrationBuilder.DropColumn(
                name: "activo",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "codigo_sector",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "estado_conexion",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "id",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "ip_local",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "sector_id",
                schema: "iot",
                table: "iot_devices");

            migrationBuilder.DropColumn(
                name: "voltaje_bateria",
                schema: "iot",
                table: "iot_devices");
        }
    }
}
