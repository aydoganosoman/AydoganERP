using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InvoiceFormDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DespatchReferences",
                schema: "finance",
                table: "invoices",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentSeriesId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InvoiceDiscountAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InvoiceDiscountRate",
                schema: "finance",
                table: "invoices",
                type: "numeric(5,2)",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "IssueTime",
                schema: "finance",
                table: "invoices",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OrderDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrderNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentDueDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentMeansCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentNote",
                schema: "finance",
                table: "invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReplacesDespatch",
                schema: "finance",
                table: "invoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "RoundingAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InvoiceDiscountShare",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            // Existing invoices refer to no despatch advice: an empty list, as new ones are written.
            migrationBuilder.Sql("""UPDATE finance.invoices SET "DespatchReferences" = '[]' WHERE "DespatchReferences" IS NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DespatchReferences",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "DocumentSeriesId",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "InvoiceDiscountAmount",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "InvoiceDiscountRate",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "IssueTime",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "OrderDate",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "OrderNumber",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PaymentDueDate",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PaymentMeansCode",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PaymentNote",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "ReplacesDespatch",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "RoundingAmount",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "InvoiceDiscountShare",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "Note",
                schema: "finance",
                table: "invoice_lines");
        }
    }
}
