using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Irrigation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateIrrigationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pump_config",
                schema: "irrigation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_bomba = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    max_valvulas_simultaneas = table.Column<int>(type: "integer", nullable: false),
                    tiempo_enfriamiento_minutos = table.Column<int>(type: "integer", nullable: false),
                    max_duracion_continua_segundos = table.Column<int>(type: "integer", nullable: false),
                    timeout_ack_segundos = table.Column<int>(type: "integer", nullable: false),
                    estado_bomba = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ultimo_apagado = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pump_config", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sectores_riego",
                schema: "irrigation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_sector = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    nombre_sector = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    duracion_defecto_segundos = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    fecha_inicio_riego_actual = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fecha_fin_programada_actual = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    duracion_solicitada_actual_segundos = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sectores_riego", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ordenes_riego",
                schema: "irrigation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sector_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_sector = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    origen = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    humedad_inicial = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    duracion_solicitada_segundos = table.Column<int>(type: "integer", nullable: false),
                    fecha_solicitud = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_inicio_real = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fecha_fin_real = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    estado_orden = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ack_apertura_recibido = table.Column<bool>(type: "boolean", nullable: false),
                    ack_cierre_recibido = table.Column<bool>(type: "boolean", nullable: false),
                    motivo_cancelacion = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    solicitud_cierre_enviada = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ordenes_riego", x => x.id);
                    table.ForeignKey(
                        name: "fk_ordenes_riego_sector",
                        column: x => x.sector_id,
                        principalSchema: "irrigation",
                        principalTable: "sectores_riego",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_riego_estado",
                schema: "irrigation",
                table: "ordenes_riego",
                column: "estado_orden");

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_riego_fecha_solicitud",
                schema: "irrigation",
                table: "ordenes_riego",
                column: "fecha_solicitud");

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_riego_sector_id",
                schema: "irrigation",
                table: "ordenes_riego",
                column: "sector_id");

            migrationBuilder.CreateIndex(
                name: "ix_sectores_riego_estado",
                schema: "irrigation",
                table: "sectores_riego",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ux_sectores_riego_codigo",
                schema: "irrigation",
                table: "sectores_riego",
                column: "codigo_sector",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ordenes_riego",
                schema: "irrigation");

            migrationBuilder.DropTable(
                name: "pump_config",
                schema: "irrigation");

            migrationBuilder.DropTable(
                name: "sectores_riego",
                schema: "irrigation");
        }
    }
}
