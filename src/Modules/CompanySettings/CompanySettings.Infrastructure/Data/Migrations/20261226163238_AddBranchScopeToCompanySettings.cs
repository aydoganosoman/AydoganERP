using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchScopeToCompanySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_document_series_TenantId_CompanyId_DocumentType",
                schema: "company_settings",
                table: "document_series");

            migrationBuilder.DropIndex(
                name: "IX_document_series_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "document_series");

            migrationBuilder.DropIndex(
                name: "IX_bank_accounts_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "bank_accounts");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_BranchId_Id",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_DocumentType_BranchId",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "DocumentType", "BranchId" },
                unique: true,
                filter: "\"IsDefault\"")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_bank_accounts_TenantId_CompanyId_BranchId_Id",
                schema: "company_settings",
                table: "bank_accounts",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.ReplaceRlsPolicyWithOptionalBranch("company_settings", "document_series");
            migrationBuilder.ReplaceRlsPolicyWithOptionalBranch("company_settings", "bank_accounts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.ReplaceRlsPolicyWithCompany("company_settings", "document_series");
            migrationBuilder.ReplaceRlsPolicyWithCompany("company_settings", "bank_accounts");

            migrationBuilder.DropIndex(
                name: "IX_document_series_TenantId_CompanyId_BranchId_Id",
                schema: "company_settings",
                table: "document_series");

            migrationBuilder.DropIndex(
                name: "IX_document_series_TenantId_CompanyId_DocumentType_BranchId",
                schema: "company_settings",
                table: "document_series");

            migrationBuilder.DropIndex(
                name: "IX_bank_accounts_TenantId_CompanyId_BranchId_Id",
                schema: "company_settings",
                table: "bank_accounts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "company_settings",
                table: "document_series");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "company_settings",
                table: "bank_accounts");

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_DocumentType",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "DocumentType" },
                unique: true,
                filter: "\"IsDefault\"");

            migrationBuilder.CreateIndex(
                name: "IX_document_series_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "document_series",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_bank_accounts_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "bank_accounts",
                columns: new[] { "TenantId", "CompanyId", "Id" });
        }
    }
}
