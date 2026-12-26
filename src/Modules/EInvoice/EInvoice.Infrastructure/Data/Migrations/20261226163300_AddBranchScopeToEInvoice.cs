using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EInvoice.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchScopeToEInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_submissions_TenantId_CompanyId_Id",
                schema: "einvoice",
                table: "submissions");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.Sql(
                "UPDATE einvoice.\"submissions\" SET \"BranchId\" = md5('aydogan-default-branch:' || \"CompanyId\"::text)::uuid WHERE \"BranchId\" IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "BranchId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.CreateIndex(
                name: "IX_submissions_TenantId_CompanyId_BranchId_Id",
                schema: "einvoice",
                table: "submissions",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.ReplaceRlsPolicyWithBranch("einvoice", "submissions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.ReplaceRlsPolicyWithCompany("einvoice", "submissions");

            migrationBuilder.DropIndex(
                name: "IX_submissions_TenantId_CompanyId_BranchId_Id",
                schema: "einvoice",
                table: "submissions");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "einvoice",
                table: "submissions");

            migrationBuilder.CreateIndex(
                name: "IX_submissions_TenantId_CompanyId_Id",
                schema: "einvoice",
                table: "submissions",
                columns: new[] { "TenantId", "CompanyId", "Id" });
        }
    }
}
