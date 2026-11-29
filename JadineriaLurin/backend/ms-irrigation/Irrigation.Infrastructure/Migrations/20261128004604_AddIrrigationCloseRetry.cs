using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Irrigation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIrrigationCloseRetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "fecha_solicitud_cierre",
                schema: "irrigation",
                table: "ordenes_riego",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "fecha_ultimo_intento_cierre",
                schema: "irrigation",
                table: "ordenes_riego",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "intentos_cierre",
                schema: "irrigation",
                table: "ordenes_riego",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "fecha_solicitud_cierre",
                schema: "irrigation",
                table: "ordenes_riego");

            migrationBuilder.DropColumn(
                name: "fecha_ultimo_intento_cierre",
                schema: "irrigation",
                table: "ordenes_riego");

            migrationBuilder.DropColumn(
                name: "intentos_cierre",
                schema: "irrigation",
                table: "ordenes_riego");
        }
    }
}
