using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLineDiscountsAndBarcode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Discounts",
                schema: "finance",
                table: "invoice_lines",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE finance.invoice_lines
                SET "Discounts" = CASE
                    WHEN "DiscountRate" > 0 THEN jsonb_build_array(jsonb_build_object('Type', 0, 'Value', "DiscountRate"))
                    ELSE '[]'::jsonb
                END
                WHERE "Discounts" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Barcode",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "Discounts",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "Barcode",
                schema: "finance",
                table: "despatch_lines");
        }
    }
}
