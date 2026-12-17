using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Customers.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CustomerCardDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BuildingNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId1",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId2",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId3",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "DoorNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Neighborhood",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                schema: "customers",
                table: "customers",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true
            );

            migrationBuilder.AddColumn<int>(
                name: "PurchaseDueDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddColumn<int>(
                name: "SalesDueDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Street",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "TaxOfficeCode",
                schema: "customers",
                table: "customers",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true
            );

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                schema: "customers",
                table: "customer_notes",
                type: "timestamp with time zone",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "customers",
                table: "customer_notes",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "BuildingNumber",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "DoorNumber",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Neighborhood",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Street",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "customer_einvoice_aliases",
                schema: "customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Alias = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    DocumentKind = table.Column<int>(type: "integer", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_einvoice_aliases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_einvoice_aliases_customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "customers",
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_customer_einvoice_aliases_CustomerId_Alias_DocumentKind",
                schema: "customers",
                table: "customer_einvoice_aliases",
                columns: new[] { "CustomerId", "Alias", "DocumentKind" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_customer_einvoice_aliases_TenantId_CompanyId_Id",
                schema: "customers",
                table: "customer_einvoice_aliases",
                columns: new[] { "TenantId", "CompanyId", "Id" }
            );

            migrationBuilder.EnableCompanyRls("customers", "customer_einvoice_aliases");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "customer_einvoice_aliases", schema: "customers");

            migrationBuilder.DropColumn(name: "BuildingNumber", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "CategoryId1", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "CategoryId2", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "CategoryId3", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "DoorNumber", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "Neighborhood", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "PostalCode", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "PurchaseDueDays", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "SalesDueDays", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "Street", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "TaxOfficeCode", schema: "customers", table: "customers");

            migrationBuilder.DropColumn(name: "CreatedAt", schema: "customers", table: "customer_notes");

            migrationBuilder.DropColumn(name: "CreatedBy", schema: "customers", table: "customer_notes");

            migrationBuilder.DropColumn(name: "BuildingNumber", schema: "customers", table: "customer_branches");

            migrationBuilder.DropColumn(name: "DoorNumber", schema: "customers", table: "customer_branches");

            migrationBuilder.DropColumn(name: "Neighborhood", schema: "customers", table: "customer_branches");

            migrationBuilder.DropColumn(name: "PostalCode", schema: "customers", table: "customer_branches");

            migrationBuilder.DropColumn(name: "Street", schema: "customers", table: "customer_branches");
        }
    }
}
