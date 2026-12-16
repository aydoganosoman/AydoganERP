using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PrepareInvoicesForEDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Currency",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "DocumentType",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "Ettn",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PartyAddressLine",
                schema: "finance",
                table: "invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyCity",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyCountry",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyDistrict",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyEmail",
                schema: "finance",
                table: "invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyName",
                schema: "finance",
                table: "invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyPhone",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyPkAlias",
                schema: "finance",
                table: "invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyTaxNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartyTaxOffice",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PayableTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnInvoiceDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnInvoiceNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Scenario",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WithholdingTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "GrossAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NetAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "VatAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "VatExemptionCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VatExemptionReason",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WithholdingAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "WithholdingCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WithholdingRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: true);

            // Existing rows: a sale in lira, the old customer name as the party, and amounts
            // recomputed with the per-line rounding the domain now uses.
            migrationBuilder.Sql("""
                UPDATE "finance"."invoices"
                SET "Kind" = 1, "ExchangeRate" = 1, "PartyName" = "CustomerName";
                """);
            migrationBuilder.Sql("""
                UPDATE "finance"."invoice_lines"
                SET "UnitCode" = 'C62',
                    "GrossAmount" = round("Quantity" * "UnitPrice", 2),
                    "NetAmount" = round("Quantity" * "UnitPrice", 2),
                    "VatAmount" = round(round("Quantity" * "UnitPrice", 2) * "VatRate" / 100, 2),
                    "LineTotal" = round("Quantity" * "UnitPrice", 2)
                                  + round(round("Quantity" * "UnitPrice", 2) * "VatRate" / 100, 2);
                """);
            migrationBuilder.Sql("""
                UPDATE "finance"."invoices" AS i
                SET "SubTotal" = t.gross, "VatTotal" = t.vat, "Total" = t.total, "PayableTotal" = t.total
                FROM (SELECT "InvoiceId", sum("GrossAmount") AS gross, sum("VatAmount") AS vat, sum("LineTotal") AS total
                      FROM "finance"."invoice_lines" GROUP BY "InvoiceId") AS t
                WHERE t."InvoiceId" = i."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_invoices_Ettn",
                schema: "finance",
                table: "invoices",
                column: "Ettn",
                unique: true,
                filter: "\"Ettn\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_DocumentNumber",
                schema: "finance",
                table: "invoices",
                columns: new[] { "TenantId", "CompanyId", "InvoiceType", "DocumentNumber" },
                unique: true,
                filter: "\"DocumentNumber\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_Ettn",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_DocumentNumber",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "DiscountTotal",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "DocumentType",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "Ettn",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyAddressLine",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyCity",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyCountry",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyDistrict",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyEmail",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyName",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyPhone",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyPkAlias",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyTaxNumber",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PartyTaxOffice",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "PayableTotal",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "ReturnInvoiceDate",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "ReturnInvoiceNumber",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "Scenario",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "WithholdingTotal",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "DiscountRate",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "GrossAmount",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "NetAmount",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "ProductCode",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "UnitCode",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "VatAmount",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "VatExemptionCode",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "VatExemptionReason",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "WithholdingAmount",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "WithholdingCode",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "WithholdingRate",
                schema: "finance",
                table: "invoice_lines");
        }
    }
}
