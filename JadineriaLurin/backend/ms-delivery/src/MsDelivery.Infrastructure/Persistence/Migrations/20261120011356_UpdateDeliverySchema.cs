using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MsDelivery.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDeliverySchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vehiculos",
                schema: "delivery",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    placa = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    marca_modelo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    capacidad_kg = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    capacidad_volumen_m3 = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehiculos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rutas_despacho",
                schema: "delivery",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_ruta = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    vehiculo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    repartidor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_despacho = table.Column<DateOnly>(type: "date", nullable: false),
                    zona_destino = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    peso_total_asignado_kg = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    volumen_total_asignado_m3 = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    estado_ruta = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rutas_despacho", x => x.id);
                    table.ForeignKey(
                        name: "fk_rutas_despacho_vehiculos_vehiculo_id",
                        column: x => x.vehiculo_id,
                        principalSchema: "delivery",
                        principalTable: "vehiculos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ordenes_despacho",
                schema: "delivery",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruta_despacho_id = table.Column<Guid>(type: "uuid", nullable: true),
                    venta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proyecto_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cliente_nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cliente_telefono = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    direccion_entrega = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    distrito = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    referencia_ubicacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    notas_especiales = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    peso_kg = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    volumen_m3 = table.Column<decimal>(type: "numeric(12,3)", nullable: false),
                    orden_secuencia = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    motivo_fallo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    foto_incidencia_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ordenes_despacho", x => x.id);
                    table.ForeignKey(
                        name: "fk_ordenes_despacho_rutas_despacho_ruta_despacho_id",
                        column: x => x.ruta_despacho_id,
                        principalSchema: "delivery",
                        principalTable: "rutas_despacho",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "pruebas_entrega",
                schema: "delivery",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden_despacho_id = table.Column<Guid>(type: "uuid", nullable: false),
                    firma_cliente_base64 = table.Column<string>(type: "text", nullable: false),
                    foto_evidencia_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    latitud = table.Column<double>(type: "double precision", nullable: false),
                    longitud = table.Column<double>(type: "double precision", nullable: false),
                    fecha_entrega = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    constancia_pdf_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    observaciones = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pruebas_entrega", x => x.id);
                    table.ForeignKey(
                        name: "fk_pruebas_entrega_ordenes_despacho_orden_despacho_id",
                        column: x => x.orden_despacho_id,
                        principalSchema: "delivery",
                        principalTable: "ordenes_despacho",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_despacho_distrito",
                schema: "delivery",
                table: "ordenes_despacho",
                column: "distrito");

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_despacho_estado",
                schema: "delivery",
                table: "ordenes_despacho",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_despacho_ruta_despacho_id_orden_secuencia",
                schema: "delivery",
                table: "ordenes_despacho",
                columns: new[] { "ruta_despacho_id", "orden_secuencia" });

            migrationBuilder.CreateIndex(
                name: "ix_ordenes_despacho_venta_id",
                schema: "delivery",
                table: "ordenes_despacho",
                column: "venta_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pruebas_entrega_orden_despacho_id",
                schema: "delivery",
                table: "pruebas_entrega",
                column: "orden_despacho_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rutas_despacho_codigo_ruta",
                schema: "delivery",
                table: "rutas_despacho",
                column: "codigo_ruta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rutas_despacho_estado_ruta",
                schema: "delivery",
                table: "rutas_despacho",
                column: "estado_ruta");

            migrationBuilder.CreateIndex(
                name: "ix_rutas_despacho_fecha_despacho",
                schema: "delivery",
                table: "rutas_despacho",
                column: "fecha_despacho");

            migrationBuilder.CreateIndex(
                name: "ix_rutas_despacho_repartidor_id",
                schema: "delivery",
                table: "rutas_despacho",
                column: "repartidor_id");

            migrationBuilder.CreateIndex(
                name: "ix_rutas_despacho_vehiculo_id",
                schema: "delivery",
                table: "rutas_despacho",
                column: "vehiculo_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehiculos_placa",
                schema: "delivery",
                table: "vehiculos",
                column: "placa",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pruebas_entrega",
                schema: "delivery");

            migrationBuilder.DropTable(
                name: "ordenes_despacho",
                schema: "delivery");

            migrationBuilder.DropTable(
                name: "rutas_despacho",
                schema: "delivery");

            migrationBuilder.DropTable(
                name: "vehiculos",
                schema: "delivery");
        }
    }
}
