using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Auth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAuthSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "estado",
                schema: "auth",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "fecha_bloqueo",
                schema: "auth",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "nombre_completo",
                schema: "auth",
                table: "users",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "public_id",
                schema: "auth",
                table: "users",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<string>(
                name: "telefono",
                schema: "auth",
                table: "users",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "codigo",
                schema: "auth",
                table: "roles",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "descripcion",
                schema: "auth",
                table: "roles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "nombre",
                schema: "auth",
                table: "roles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "public_id",
                schema: "auth",
                table: "roles",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "public_id",
                schema: "auth",
                table: "password_recovery_tokens",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "public_id",
                schema: "auth",
                table: "login_histories",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.CreateTable(
                name: "permisos",
                schema: "auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    codigo_permiso = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    modulo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permisos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sesiones_auditoria",
                schema: "auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    usuario_id = table.Column<int>(type: "integer", nullable: true),
                    username_intentado = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fecha_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_expiracion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    direccion_ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    token_jwt_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    exitoso = table.Column<bool>(type: "boolean", nullable: false),
                    motivo_fallo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    revocado = table.Column<bool>(type: "boolean", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sesiones_auditoria", x => x.id);
                    table.ForeignKey(
                        name: "fk_sesiones_auditoria_users_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "auth",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "usuario_roles",
                schema: "auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    usuario_id = table.Column<int>(type: "integer", nullable: false),
                    rol_id = table.Column<int>(type: "integer", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuario_roles_roles_rol_id",
                        column: x => x.rol_id,
                        principalSchema: "auth",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_usuario_roles_users_usuario_id",
                        column: x => x.usuario_id,
                        principalSchema: "auth",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "rol_permisos",
                schema: "auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    rol_id = table.Column<int>(type: "integer", nullable: false),
                    permiso_id = table.Column<int>(type: "integer", nullable: false),
                    public_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rol_permisos", x => x.id);
                    table.ForeignKey(
                        name: "fk_rol_permisos_permisos_permiso_id",
                        column: x => x.permiso_id,
                        principalSchema: "auth",
                        principalTable: "permisos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_rol_permisos_roles_rol_id",
                        column: x => x.rol_id,
                        principalSchema: "auth",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Backfill de columnas nuevas para filas creadas por InitialCreate.
            migrationBuilder.Sql("""
                UPDATE auth.users
                SET public_id = gen_random_uuid()
                WHERE public_id = '00000000-0000-0000-0000-000000000000';

                UPDATE auth.users
                SET estado = 'Activo',
                    nombre_completo = COALESCE(NULLIF(nombre_completo, ''), username)
                WHERE estado = '' OR nombre_completo = '';

                UPDATE auth.roles
                SET public_id = gen_random_uuid()
                WHERE public_id = '00000000-0000-0000-0000-000000000000';

                UPDATE auth.roles
                SET codigo = name,
                    nombre = name,
                    descripcion = name
                WHERE codigo = '' OR nombre = '' OR descripcion = '';

                UPDATE auth.login_histories
                SET public_id = gen_random_uuid()
                WHERE public_id = '00000000-0000-0000-0000-000000000000';

                UPDATE auth.password_recovery_tokens
                SET public_id = gen_random_uuid()
                WHERE public_id = '00000000-0000-0000-0000-000000000000';
                """);

            migrationBuilder.CreateIndex(
                name: "ix_users_public_id",
                schema: "auth",
                table: "users",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roles_codigo",
                schema: "auth",
                table: "roles",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roles_public_id",
                schema: "auth",
                table: "roles",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_password_recovery_tokens_public_id",
                schema: "auth",
                table: "password_recovery_tokens",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_login_histories_public_id",
                schema: "auth",
                table: "login_histories",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_permisos_codigo_permiso",
                schema: "auth",
                table: "permisos",
                column: "codigo_permiso",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_permisos_modulo",
                schema: "auth",
                table: "permisos",
                column: "modulo");

            migrationBuilder.CreateIndex(
                name: "ix_permisos_public_id",
                schema: "auth",
                table: "permisos",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rol_permisos_permiso_id",
                schema: "auth",
                table: "rol_permisos",
                column: "permiso_id");

            migrationBuilder.CreateIndex(
                name: "ix_rol_permisos_public_id",
                schema: "auth",
                table: "rol_permisos",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rol_permisos_rol_id_permiso_id",
                schema: "auth",
                table: "rol_permisos",
                columns: new[] { "rol_id", "permiso_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sesiones_auditoria_fecha_inicio",
                schema: "auth",
                table: "sesiones_auditoria",
                column: "fecha_inicio");

            migrationBuilder.CreateIndex(
                name: "ix_sesiones_auditoria_public_id",
                schema: "auth",
                table: "sesiones_auditoria",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sesiones_auditoria_token_jwt_id",
                schema: "auth",
                table: "sesiones_auditoria",
                column: "token_jwt_id");

            migrationBuilder.CreateIndex(
                name: "ix_sesiones_auditoria_usuario_id",
                schema: "auth",
                table: "sesiones_auditoria",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_roles_public_id",
                schema: "auth",
                table: "usuario_roles",
                column: "public_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuario_roles_rol_id",
                schema: "auth",
                table: "usuario_roles",
                column: "rol_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_roles_usuario_id_rol_id",
                schema: "auth",
                table: "usuario_roles",
                columns: new[] { "usuario_id", "rol_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rol_permisos",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "sesiones_auditoria",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "usuario_roles",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "permisos",
                schema: "auth");

            migrationBuilder.DropIndex(
                name: "ix_users_public_id",
                schema: "auth",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_roles_codigo",
                schema: "auth",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_roles_public_id",
                schema: "auth",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_password_recovery_tokens_public_id",
                schema: "auth",
                table: "password_recovery_tokens");

            migrationBuilder.DropIndex(
                name: "ix_login_histories_public_id",
                schema: "auth",
                table: "login_histories");

            migrationBuilder.DropColumn(
                name: "estado",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "fecha_bloqueo",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "nombre_completo",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "public_id",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "telefono",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "codigo",
                schema: "auth",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "descripcion",
                schema: "auth",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "nombre",
                schema: "auth",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "public_id",
                schema: "auth",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "public_id",
                schema: "auth",
                table: "password_recovery_tokens");

            migrationBuilder.DropColumn(
                name: "public_id",
                schema: "auth",
                table: "login_histories");
        }
    }
}
