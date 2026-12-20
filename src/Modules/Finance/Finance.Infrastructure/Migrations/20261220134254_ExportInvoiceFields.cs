using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ExportInvoiceFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IncotermsCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransportModeCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomsCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IncotermsCode",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "TransportModeCode",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "CustomsCode",
                schema: "finance",
                table: "invoice_lines");
        }
    }
}
