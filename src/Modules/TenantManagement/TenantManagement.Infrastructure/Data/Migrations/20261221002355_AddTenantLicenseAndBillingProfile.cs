using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantLicenseAndBillingProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GracePeriodDays",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.AddColumn<DateTime>(
                name: "LicenseEndsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LicenseStartsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LicenseStatus",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "SuspensionReason",
                schema: "master",
                table: "tenants",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TrialEndsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "tenant_billing_profiles",
                schema: "master",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerType = table.Column<int>(type: "integer", nullable: false),
                    LegalTitle = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    TaxNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TaxOffice = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    MersisNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    TradeRegisterNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsEInvoiceTaxpayer = table.Column<bool>(type: "boolean", nullable: false),
                    EInvoiceAlias = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "Türkiye"),
                    CityId = table.Column<Guid>(type: "uuid", nullable: true),
                    DistrictId = table.Column<Guid>(type: "uuid", nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    AddressLine = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ContactName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    BillingEmail = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    BillingCurrency = table.Column<int>(type: "integer", nullable: false),
                    BillingCycle = table.Column<int>(type: "integer", nullable: false),
                    ContractNo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AdminNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_billing_profiles", x => x.TenantId);
                    table.ForeignKey(
                        name: "FK_tenant_billing_profiles_tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "master",
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tenants_LicenseEndsAt",
                schema: "master",
                table: "tenants",
                column: "LicenseEndsAt");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_billing_profiles_TaxNumber",
                schema: "master",
                table: "tenant_billing_profiles",
                column: "TaxNumber");

            migrationBuilder.Sql("UPDATE master.tenants SET \"LicenseStatus\" = 4 WHERE NOT \"IsActive\";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tenant_billing_profiles",
                schema: "master");

            migrationBuilder.DropIndex(
                name: "IX_tenants_LicenseEndsAt",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "GracePeriodDays",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "LicenseEndsAt",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "LicenseStartsAt",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "LicenseStatus",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "SuspensionReason",
                schema: "master",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "TrialEndsAt",
                schema: "master",
                table: "tenants");
        }
    }
}
