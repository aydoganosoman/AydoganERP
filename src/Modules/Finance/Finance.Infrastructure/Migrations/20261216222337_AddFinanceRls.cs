using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Lines take the tenant and company of their invoice; the zero default only exists for this step.
            migrationBuilder.Sql("""
                UPDATE "finance"."invoice_lines" AS l
                SET "TenantId" = i."TenantId", "CompanyId" = i."CompanyId"
                FROM "finance"."invoices" AS i
                WHERE i."Id" = l."InvoiceId";
                """);
            migrationBuilder.Sql("""ALTER TABLE "finance"."invoice_lines" ALTER COLUMN "TenantId" DROP DEFAULT;""");
            migrationBuilder.Sql("""ALTER TABLE "finance"."invoice_lines" ALTER COLUMN "CompanyId" DROP DEFAULT;""");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_TenantId_CompanyId_Id",
                schema: "finance",
                table: "invoice_lines",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("finance", "invoices");
            migrationBuilder.EnableCompanyRls("finance", "invoice_lines");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "invoices", "invoice_lines" })
            {
                migrationBuilder.Sql($"""DROP POLICY IF EXISTS tenant_isolation_policy ON "finance"."{table}";""");
                migrationBuilder.Sql($"""ALTER TABLE "finance"."{table}" NO FORCE ROW LEVEL SECURITY;""");
                migrationBuilder.Sql($"""ALTER TABLE "finance"."{table}" DISABLE ROW LEVEL SECURITY;""");
            }

            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_TenantId_CompanyId_Id",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                schema: "finance",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "finance",
                table: "invoice_lines");
        }
    }
}
