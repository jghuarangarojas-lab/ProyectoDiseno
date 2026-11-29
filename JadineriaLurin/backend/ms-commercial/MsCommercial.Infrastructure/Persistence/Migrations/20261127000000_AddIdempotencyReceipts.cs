using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MsCommercial.Infrastructure.Persistence;

#nullable disable

namespace MsCommercial.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Recibo de idempotencia compartido por réplicas y conservación del CDR
    /// cuando un reenvío a SUNAT termina en contingencia.
    /// </summary>
    [DbContext(typeof(CommercialDbContext))]
    [Migration("20261127000000_AddIdempotencyReceipts")]
    public partial class AddIdempotencyReceipts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "contingency_reason",
                schema: "commercial",
                table: "invoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "sunat_retry_attempts",
                schema: "commercial",
                table: "invoices",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "next_sunat_retry_at",
                schema: "commercial",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "idempotency_receipts",
                schema: "commercial",
                columns: table => new
                {
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    payload_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    sale_status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    delivery_request = table.Column<string>(type: "jsonb", nullable: true),
                    delivery_error = table.Column<string>(type: "text", nullable: true),
                    delivery_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_idempotency_receipts", x => x.sale_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_idempotency_receipts_idempotency_key",
                schema: "commercial",
                table: "idempotency_receipts",
                column: "idempotency_key",
                unique: true,
                filter: "idempotency_key IS NOT NULL");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idempotency_receipts",
                schema: "commercial");

            migrationBuilder.DropColumn(
                name: "next_sunat_retry_at",
                schema: "commercial",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "sunat_retry_attempts",
                schema: "commercial",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "contingency_reason",
                schema: "commercial",
                table: "invoices");
        }
    }
}
