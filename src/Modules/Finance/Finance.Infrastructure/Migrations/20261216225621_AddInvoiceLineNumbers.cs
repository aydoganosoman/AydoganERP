using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceLineNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_InvoiceId",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.AddColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "invoice_lines",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Existing lines had no order; number them in a stable one so the unique index holds.
            migrationBuilder.Sql("""
                UPDATE "finance"."invoice_lines" AS l
                SET "LineNumber" = n.number
                FROM (SELECT "Id", row_number() OVER (PARTITION BY "InvoiceId" ORDER BY "Id") AS number
                      FROM "finance"."invoice_lines") AS n
                WHERE n."Id" = l."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_InvoiceId_LineNumber",
                schema: "finance",
                table: "invoice_lines",
                columns: new[] { "InvoiceId", "LineNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_InvoiceId_LineNumber",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "LineNumber",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_InvoiceId",
                schema: "finance",
                table: "invoice_lines",
                column: "InvoiceId");
        }
    }
}
