using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IncomingNumberPerSeller : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_DocumentNumber",
                schema: "finance",
                table: "invoices");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_DocumentNumber",
                schema: "finance",
                table: "invoices",
                columns: new[] { "TenantId", "CompanyId", "InvoiceType", "DocumentNumber" },
                unique: true,
                filter: "\"DocumentNumber\" IS NOT NULL AND \"InvoiceType\" = 0");

            // Incoming: the seller's number is unique per seller VKN. Written here as EF cannot index the owned
            // party's column; a missing VKN counts as one seller, so such invoices still cannot repeat a number.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "IX_invoices_incoming_seller_number" ON finance.invoices
                    ("TenantId", "CompanyId", (COALESCE("PartyTaxNumber", '')), "DocumentNumber")
                    WHERE "DocumentNumber" IS NOT NULL AND "InvoiceType" = 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX finance.\"IX_invoices_incoming_seller_number\";");

            migrationBuilder.DropIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_DocumentNumber",
                schema: "finance",
                table: "invoices");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_DocumentNumber",
                schema: "finance",
                table: "invoices",
                columns: new[] { "TenantId", "CompanyId", "InvoiceType", "DocumentNumber" },
                unique: true,
                filter: "\"DocumentNumber\" IS NOT NULL");
        }
    }
}
