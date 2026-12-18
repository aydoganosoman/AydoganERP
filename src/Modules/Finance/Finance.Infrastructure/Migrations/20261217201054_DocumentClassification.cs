using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DocumentClassification : Migration
    {
        /// <summary>Existing documents start unclassified (no tags).</summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "invoices",
                type: "uuid[]",
                nullable: false,
                defaultValueSql: "'{}'::uuid[]");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "despatches",
                type: "uuid[]",
                nullable: false,
                defaultValueSql: "'{}'::uuid[]");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_CategoryId",
                schema: "finance",
                table: "invoices",
                column: "CategoryId",
                filter: "\"CategoryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_FolderId",
                schema: "finance",
                table: "invoices",
                column: "FolderId",
                filter: "\"FolderId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TagIds",
                schema: "finance",
                table: "invoices",
                column: "TagIds")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_despatches_CategoryId",
                schema: "finance",
                table: "despatches",
                column: "CategoryId",
                filter: "\"CategoryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_despatches_FolderId",
                schema: "finance",
                table: "despatches",
                column: "FolderId",
                filter: "\"FolderId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_despatches_TagIds",
                schema: "finance",
                table: "despatches",
                column: "TagIds")
                .Annotation("Npgsql:IndexMethod", "gin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_CategoryId",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_invoices_FolderId",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_invoices_TagIds",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_despatches_CategoryId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropIndex(
                name: "IX_despatches_FolderId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropIndex(
                name: "IX_despatches_TagIds",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "FolderId",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "TagIds",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropColumn(
                name: "FolderId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropColumn(
                name: "TagIds",
                schema: "finance",
                table: "despatches");
        }
    }
}
