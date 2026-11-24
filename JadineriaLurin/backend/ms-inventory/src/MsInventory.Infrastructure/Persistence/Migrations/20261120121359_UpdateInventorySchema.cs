using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MsInventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateInventorySchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categorias",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    tipo_catalogo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categorias", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "especies_vegetales",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre_comun = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    nombre_cientifico = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tipo_planta = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tiempo_maduracion_dias = table.Column<int>(type: "integer", nullable: false),
                    precio_unitario = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    imagen_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_especies_vegetales", x => x.id);
                    table.ForeignKey(
                        name: "fk_especies_vegetales_categorias_categoria_id",
                        column: x => x.categoria_id,
                        principalSchema: "inventory",
                        principalTable: "categorias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "productos_insumo",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tipo_insumo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    stock_actual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    stock_minimo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    precio_unitario = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    unidad_medida = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    fecha_vencimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    imagen_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_productos_insumo", x => x.id);
                    table.ForeignKey(
                        name: "fk_productos_insumo_categorias_categoria_id",
                        column: x => x.categoria_id,
                        principalSchema: "inventory",
                        principalTable: "categorias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lotes_cultivo",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_lote = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    especie_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cantidad_inicial = table.Column<int>(type: "integer", nullable: false),
                    cantidad_actual = table.Column<int>(type: "integer", nullable: false),
                    fecha_siembra = table.Column<DateOnly>(type: "date", nullable: false),
                    fecha_vencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    sector = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    nave_invernadero = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    mesa_bancal = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lotes_cultivo", x => x.id);
                    table.ForeignKey(
                        name: "fk_lotes_cultivo_especies_vegetales_especie_id",
                        column: x => x.especie_id,
                        principalSchema: "inventory",
                        principalTable: "especies_vegetales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registros_merma",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    lote_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cantidad_afectada = table.Column<int>(type: "integer", nullable: false),
                    causa = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    fecha_registro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    evidencia_fotografica_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    observaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    registrado_por_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_registros_merma", x => x.id);
                    table.ForeignKey(
                        name: "fk_registros_merma_lotes_lote_id",
                        column: x => x.lote_id,
                        principalSchema: "inventory",
                        principalTable: "lotes_cultivo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_categorias_nombre",
                schema: "inventory",
                table: "categorias",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_especies_vegetales_categoria_id",
                schema: "inventory",
                table: "especies_vegetales",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_especies_vegetales_nombre_comun",
                schema: "inventory",
                table: "especies_vegetales",
                column: "nombre_comun");

            migrationBuilder.CreateIndex(
                name: "ix_especies_vegetales_sku",
                schema: "inventory",
                table: "especies_vegetales",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lotes_cultivo_codigo_lote",
                schema: "inventory",
                table: "lotes_cultivo",
                column: "codigo_lote",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lotes_cultivo_especie_id",
                schema: "inventory",
                table: "lotes_cultivo",
                column: "especie_id");

            migrationBuilder.CreateIndex(
                name: "ix_lotes_cultivo_estado",
                schema: "inventory",
                table: "lotes_cultivo",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_lotes_cultivo_fecha_vencimiento",
                schema: "inventory",
                table: "lotes_cultivo",
                column: "fecha_vencimiento");

            migrationBuilder.CreateIndex(
                name: "ix_productos_insumo_categoria_id",
                schema: "inventory",
                table: "productos_insumo",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_productos_insumo_sku",
                schema: "inventory",
                table: "productos_insumo",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_productos_insumo_tipo_insumo",
                schema: "inventory",
                table: "productos_insumo",
                column: "tipo_insumo");

            migrationBuilder.CreateIndex(
                name: "ix_registros_merma_fecha_registro",
                schema: "inventory",
                table: "registros_merma",
                column: "fecha_registro");

            migrationBuilder.CreateIndex(
                name: "ix_registros_merma_lote_id",
                schema: "inventory",
                table: "registros_merma",
                column: "lote_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "productos_insumo",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "registros_merma",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "lotes_cultivo",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "especies_vegetales",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "categorias",
                schema: "inventory");
        }
    }
}
