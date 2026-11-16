using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MsCommercial.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "commercial");

            migrationBuilder.CreateTable(
                name: "cash_registers",
                schema: "commercial",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cashier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opened_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    initial_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    cash_sales_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    digital_sales_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    final_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cash_registers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "invoice_series",
                schema: "commercial",
                columns: table => new
                {
                    series = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    last_number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoice_series", x => x.series);
                });

            migrationBuilder.CreateTable(
                name: "sales",
                schema: "commercial",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    cash_register_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sold_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    customer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    customer_document_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    customer_document_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    cashier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    discount_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    igv = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    payment_method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    amount_received = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    change_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    requires_delivery = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sales", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "invoices",
                schema: "commercial",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    series = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    invoice_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sunat_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    xml_content = table.Column<string>(type: "text", nullable: false),
                    xml_digest = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cdr_response = table.Column<string>(type: "text", nullable: true),
                    qr_data = table.Column<string>(type: "text", nullable: false),
                    pdf_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    issued_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoices", x => x.id);
                    table.ForeignKey(
                        name: "fk_invoices_ventas_venta_id",
                        column: x => x.sale_id,
                        principalSchema: "commercial",
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_items",
                schema: "commercial",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    product_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    item_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    item_discount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    item_subtotal = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sale_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_sale_items_ventas_venta_id",
                        column: x => x.sale_id,
                        principalSchema: "commercial",
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cash_registers_cashier_id",
                schema: "commercial",
                table: "cash_registers",
                column: "cashier_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_registers_cashier_id_status",
                schema: "commercial",
                table: "cash_registers",
                columns: new[] { "cashier_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_invoices_series_number",
                schema: "commercial",
                table: "invoices",
                columns: new[] { "series", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoices_venta_id",
                schema: "commercial",
                table: "invoices",
                column: "sale_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_venta_id",
                schema: "commercial",
                table: "sale_items",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_cash_register_id",
                schema: "commercial",
                table: "sales",
                column: "cash_register_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_sale_code",
                schema: "commercial",
                table: "sales",
                column: "sale_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sales_sold_at",
                schema: "commercial",
                table: "sales",
                column: "sold_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_registers",
                schema: "commercial");

            migrationBuilder.DropTable(
                name: "invoice_series",
                schema: "commercial");

            migrationBuilder.DropTable(
                name: "invoices",
                schema: "commercial");

            migrationBuilder.DropTable(
                name: "sale_items",
                schema: "commercial");

            migrationBuilder.DropTable(
                name: "sales",
                schema: "commercial");
        }
    }
}
