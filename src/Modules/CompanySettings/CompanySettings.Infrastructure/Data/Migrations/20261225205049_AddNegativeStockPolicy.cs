using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNegativeStockPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NegativeStockPolicy",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NegativeStockPolicy",
                schema: "company_settings",
                table: "company_defaults");
        }
    }
}
