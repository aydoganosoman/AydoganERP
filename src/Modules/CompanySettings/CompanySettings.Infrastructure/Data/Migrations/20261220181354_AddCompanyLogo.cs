using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyLogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LogoContentType",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoFileName",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoObjectKey",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LogoContentType",
                schema: "company_settings",
                table: "company_defaults");

            migrationBuilder.DropColumn(
                name: "LogoFileName",
                schema: "company_settings",
                table: "company_defaults");

            migrationBuilder.DropColumn(
                name: "LogoObjectKey",
                schema: "company_settings",
                table: "company_defaults");
        }
    }
}
