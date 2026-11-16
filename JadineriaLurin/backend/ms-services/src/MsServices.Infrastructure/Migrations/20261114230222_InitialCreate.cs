using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MsServices.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "services");

            migrationBuilder.CreateTable(
                name: "citas_mantenimiento",
                schema: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proyecto_id = table.Column<Guid>(type: "uuid", nullable: true),
                    jardinero_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_servicio = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    fecha_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_fin = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    direccion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    estado_pago = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    estado_cita = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    notas_campo = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_citas_mantenimiento", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "servicios_catalogo",
                schema: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: false),
                    categoria = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    precio_referencial = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    imagen_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_servicios_catalogo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "proyectos_paisajismo",
                schema: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_proyecto = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    servicio_catalogo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_proyecto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descripcion_requerimiento = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    direccion_obra = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    presupuesto_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    descripcion_tecnica = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    comentarios_cliente = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    fecha_actualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_proyectos_paisajismo", x => x.id);
                    table.ForeignKey(
                        name: "fk_proyectos_paisajismo_servicios_catalogo_servicio_catalogo_id",
                        column: x => x.servicio_catalogo_id,
                        principalSchema: "services",
                        principalTable: "servicios_catalogo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "archivos_tecnicos",
                schema: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    proyecto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_archivo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    tipo_archivo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    url_archivo = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    version = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    fecha_subida = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_archivos_tecnicos", x => x.id);
                    table.ForeignKey(
                        name: "fk_archivos_tecnicos_proyectos_paisajismo_proyecto_id",
                        column: x => x.proyecto_id,
                        principalSchema: "services",
                        principalTable: "proyectos_paisajismo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "contratos",
                schema: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    proyecto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_firma = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    firma_cliente_base64 = table.Column<string>(type: "text", nullable: false),
                    ip_cliente = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    coordenadas_gps = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    hash_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    pdf_url = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    firmado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contratos", x => x.id);
                    table.ForeignKey(
                        name: "fk_contratos_proyectos_paisajismo_proyecto_id",
                        column: x => x.proyecto_id,
                        principalSchema: "services",
                        principalTable: "proyectos_paisajismo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cuotas_pago",
                schema: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    proyecto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_cuota = table.Column<int>(type: "integer", nullable: false),
                    concepto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    monto = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    fecha_vencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    estado_pago = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    fecha_pago = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cuotas_pago", x => x.id);
                    table.ForeignKey(
                        name: "fk_cuotas_pago_proyectos_paisajismo_proyecto_id",
                        column: x => x.proyecto_id,
                        principalSchema: "services",
                        principalTable: "proyectos_paisajismo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_archivos_tecnicos_proyecto_id_tipo_archivo",
                schema: "services",
                table: "archivos_tecnicos",
                columns: new[] { "proyecto_id", "tipo_archivo" });

            migrationBuilder.CreateIndex(
                name: "ix_citas_mantenimiento_cliente_id",
                schema: "services",
                table: "citas_mantenimiento",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_citas_mantenimiento_estado_cita",
                schema: "services",
                table: "citas_mantenimiento",
                column: "estado_cita");

            migrationBuilder.CreateIndex(
                name: "ix_citas_mantenimiento_estado_pago",
                schema: "services",
                table: "citas_mantenimiento",
                column: "estado_pago");

            migrationBuilder.CreateIndex(
                name: "ix_citas_mantenimiento_fecha_inicio_fecha_fin",
                schema: "services",
                table: "citas_mantenimiento",
                columns: new[] { "fecha_inicio", "fecha_fin" });

            migrationBuilder.CreateIndex(
                name: "ix_citas_mantenimiento_jardinero_id_fecha_inicio_fecha_fin",
                schema: "services",
                table: "citas_mantenimiento",
                columns: new[] { "jardinero_id", "fecha_inicio", "fecha_fin" });

            migrationBuilder.CreateIndex(
                name: "ix_contratos_hash_sha256",
                schema: "services",
                table: "contratos",
                column: "hash_sha256");

            migrationBuilder.CreateIndex(
                name: "ix_contratos_proyecto_id",
                schema: "services",
                table: "contratos",
                column: "proyecto_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cuotas_pago_proyecto_id_numero_cuota",
                schema: "services",
                table: "cuotas_pago",
                columns: new[] { "proyecto_id", "numero_cuota" });

            migrationBuilder.CreateIndex(
                name: "ix_proyectos_paisajismo_cliente_id",
                schema: "services",
                table: "proyectos_paisajismo",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_proyectos_paisajismo_codigo_proyecto",
                schema: "services",
                table: "proyectos_paisajismo",
                column: "codigo_proyecto",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_proyectos_paisajismo_estado",
                schema: "services",
                table: "proyectos_paisajismo",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_proyectos_paisajismo_servicio_catalogo_id",
                schema: "services",
                table: "proyectos_paisajismo",
                column: "servicio_catalogo_id");

            migrationBuilder.CreateIndex(
                name: "ix_servicios_catalogo_activo",
                schema: "services",
                table: "servicios_catalogo",
                column: "activo");

            migrationBuilder.CreateIndex(
                name: "ix_servicios_catalogo_categoria",
                schema: "services",
                table: "servicios_catalogo",
                column: "categoria");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "archivos_tecnicos",
                schema: "services");

            migrationBuilder.DropTable(
                name: "citas_mantenimiento",
                schema: "services");

            migrationBuilder.DropTable(
                name: "contratos",
                schema: "services");

            migrationBuilder.DropTable(
                name: "cuotas_pago",
                schema: "services");

            migrationBuilder.DropTable(
                name: "proyectos_paisajismo",
                schema: "services");

            migrationBuilder.DropTable(
                name: "servicios_catalogo",
                schema: "services");
        }
    }
}
