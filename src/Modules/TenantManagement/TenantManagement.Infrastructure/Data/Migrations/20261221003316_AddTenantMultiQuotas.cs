using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantMultiQuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompanyLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MonthlyEInvoiceLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StorageQuotaMbOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompanyLimitOverride",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "MonthlyEInvoiceLimitOverride",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "StorageQuotaMbOverride",
                schema: "master",
                table: "tenants");
        }
    }
}
