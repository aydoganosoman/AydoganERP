using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchDefaultCashAccountId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DefaultCashAccountId",
                schema: "master",
                table: "branches",
                type: "uuid",
                nullable: true,
                comment: "Şubeye bağlı varsayılan nakit kasa kimliği (AppDb finance.financial_accounts.Id; gevşek bağlı).");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultCashAccountId",
                schema: "master",
                table: "branches");
        }
    }
}
