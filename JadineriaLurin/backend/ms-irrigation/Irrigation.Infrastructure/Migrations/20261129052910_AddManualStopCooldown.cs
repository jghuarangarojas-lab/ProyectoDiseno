using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Irrigation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddManualStopCooldown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "fecha_ultima_detencion_manual_utc",
                schema: "irrigation",
                table: "sectores_riego",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "fecha_ultima_detencion_manual_utc",
                schema: "irrigation",
                table: "sectores_riego");
        }
    }
}
