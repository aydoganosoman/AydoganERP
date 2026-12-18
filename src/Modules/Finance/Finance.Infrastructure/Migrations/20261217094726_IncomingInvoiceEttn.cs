using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IncomingInvoiceEttn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_Ettn",
                schema: "finance",
                table: "invoices");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_Ettn",
                schema: "finance",
                table: "invoices",
                columns: new[] { "TenantId", "CompanyId", "InvoiceType", "Ettn" },
                unique: true,
                filter: "\"Ettn\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_TenantId_CompanyId_InvoiceType_Ettn",
                schema: "finance",
                table: "invoices");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_Ettn",
                schema: "finance",
                table: "invoices",
                column: "Ettn",
                unique: true,
                filter: "\"Ettn\" IS NOT NULL");
        }
    }
}
