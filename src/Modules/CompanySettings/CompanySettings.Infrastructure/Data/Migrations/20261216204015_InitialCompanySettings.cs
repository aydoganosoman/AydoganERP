using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCompanySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "company_settings");

            migrationBuilder.CreateTable(
                name: "bank_accounts",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BankName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    BranchName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    AccountNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccountName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Iban = table.Column<string>(type: "character varying(34)", maxLength: 34, nullable: false),
                    SwiftCode = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    Currency = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "document_series",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_series", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "document_series_counters",
                schema: "company_settings",
                columns: table => new
                {
                    SeriesId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    LastNumber = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_series_counters", x => new { x.SeriesId, x.Year });
                    table.ForeignKey(
                        name: "FK_document_series_counters_document_series_SeriesId",
                        column: x => x.SeriesId,
                        principalSchema: "company_settings",
                        principalTable: "document_series",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bank_accounts_TenantId_CompanyId_Iban",
                schema: "company_settings",
                table: "bank_accounts",
                columns: new[] { "TenantId", "CompanyId", "Iban" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bank_accounts_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "bank_accounts",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_DocumentType",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "DocumentType" },
                unique: true,
                filter: "\"IsDefault\"");

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_DocumentType_Prefix",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "DocumentType", "Prefix" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("company_settings", "bank_accounts");
            migrationBuilder.EnableCompanyRls("company_settings", "document_series");
            migrationBuilder.EnableCompanyRls("company_settings", "document_series_counters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bank_accounts",
                schema: "company_settings");

            migrationBuilder.DropTable(
                name: "document_series_counters",
                schema: "company_settings");

            migrationBuilder.DropTable(
                name: "document_series",
                schema: "company_settings");
        }
    }
}
