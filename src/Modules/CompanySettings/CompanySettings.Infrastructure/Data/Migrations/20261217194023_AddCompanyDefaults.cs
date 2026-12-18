using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "company_defaults",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    PriceIncludesVat = table.Column<bool>(type: "boolean", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Currency = table.Column<int>(type: "integer", nullable: false),
                    InvoiceScenario = table.Column<int>(type: "integer", nullable: false),
                    SalesDueDays = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_defaults", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_company_defaults_TenantId_CompanyId",
                schema: "company_settings",
                table: "company_defaults",
                columns: new[] { "TenantId", "CompanyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_company_defaults_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "company_defaults",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("company_settings", "company_defaults");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "company_defaults",
                schema: "company_settings");
        }
    }
}
