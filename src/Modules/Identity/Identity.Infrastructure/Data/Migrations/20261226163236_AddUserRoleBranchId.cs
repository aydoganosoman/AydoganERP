using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRoleBranchId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_roles_UserId_RoleId_TenantId_CompanyId",
                schema: "master",
                table: "user_roles");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_UserId_RoleId_TenantId_CompanyId_BranchId",
                schema: "master",
                table: "user_roles",
                columns: new[] { "UserId", "RoleId", "TenantId", "CompanyId", "BranchId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_user_roles_UserId_RoleId_TenantId_CompanyId_BranchId",
                schema: "master",
                table: "user_roles");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "master",
                table: "user_roles");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_UserId_RoleId_TenantId_CompanyId",
                schema: "master",
                table: "user_roles",
                columns: new[] { "UserId", "RoleId", "TenantId", "CompanyId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }
    }
}
