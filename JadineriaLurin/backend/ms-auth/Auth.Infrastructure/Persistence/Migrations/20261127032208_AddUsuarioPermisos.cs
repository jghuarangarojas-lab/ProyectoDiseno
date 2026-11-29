using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Auth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsuarioPermisos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "usuario_permisos",
                schema: "auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    usuario_id = table.Column<int>(type: "integer", nullable: false),
                    permiso_id = table.Column<int>(type: "integer", nullable: false),
                    tipo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_permisos", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuario_permisos_permisos_permiso_id",
                        column: x => x.permiso_id,
                        principalSchema: "auth",
                        principalTable: "permisos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_usuario_permisos_users_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "auth",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_usuario_permisos_permiso_id",
                schema: "auth",
                table: "usuario_permisos",
                column: "permiso_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_permisos_public_id",
                schema: "auth",
                table: "usuario_permisos",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuario_permisos_usuario_id_permiso_id",
                schema: "auth",
                table: "usuario_permisos",
                columns: new[] { "usuario_id", "permiso_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "usuario_permisos",
                schema: "auth");
        }
    }
}
