using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SharedUsageAreaAndActive : Migration
    {
        /// <summary>Existing records stay active and, with no usage area, offered everywhere.</summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "tag_groups",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "UsageArea",
                schema: "shared",
                table: "tag_groups",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "groups",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "UsageArea",
                schema: "shared",
                table: "groups",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "folders",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "GroupId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "categories",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_categories_GroupId",
                schema: "shared",
                table: "categories",
                column: "GroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_categories_groups_GroupId",
                schema: "shared",
                table: "categories",
                column: "GroupId",
                principalSchema: "shared",
                principalTable: "groups",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_categories_groups_GroupId",
                schema: "shared",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "IX_categories_GroupId",
                schema: "shared",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "shared",
                table: "tag_groups");

            migrationBuilder.DropColumn(
                name: "UsageArea",
                schema: "shared",
                table: "tag_groups");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "shared",
                table: "groups");

            migrationBuilder.DropColumn(
                name: "UsageArea",
                schema: "shared",
                table: "groups");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "shared",
                table: "folders");

            migrationBuilder.DropColumn(
                name: "GroupId",
                schema: "shared",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "shared",
                table: "categories");
        }
    }
}
