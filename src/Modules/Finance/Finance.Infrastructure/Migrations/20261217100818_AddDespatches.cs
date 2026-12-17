using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDespatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "despatches",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Ettn = table.Column<Guid>(type: "uuid", nullable: true),
                    DespatchDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ShipmentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    PartyTaxNumber = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    PartyName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    PartyTaxOffice = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PartyCountry = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PartyCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PartyDistrict = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PartyAddressLine = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PartyEmail = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    PartyPhone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PartyPkAlias = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CustomerName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CarrierTaxNumber = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    CarrierName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    DriverName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DriverSurname = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DriverIdNumber = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    VehiclePlate = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TrailerPlate = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CarrierCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CarrierDistrict = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DeliveryCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DeliveryDistrict = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DeliveryAddressLine = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_despatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "despatch_lines",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DespatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_despatch_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_despatch_lines_despatches_DespatchId",
                        column: x => x.DespatchId,
                        principalSchema: "finance",
                        principalTable: "despatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_despatch_lines_DespatchId_LineNumber",
                schema: "finance",
                table: "despatch_lines",
                columns: new[] { "DespatchId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_despatch_lines_TenantId_CompanyId_Id",
                schema: "finance",
                table: "despatch_lines",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_despatches_Ettn",
                schema: "finance",
                table: "despatches",
                column: "Ettn",
                unique: true,
                filter: "\"Ettn\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_despatches_TenantId_CompanyId_DespatchDate",
                schema: "finance",
                table: "despatches",
                columns: new[] { "TenantId", "CompanyId", "DespatchDate" });

            migrationBuilder.CreateIndex(
                name: "IX_despatches_TenantId_CompanyId_DocumentNumber",
                schema: "finance",
                table: "despatches",
                columns: new[] { "TenantId", "CompanyId", "DocumentNumber" },
                unique: true,
                filter: "\"DocumentNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_despatches_TenantId_CompanyId_Id",
                schema: "finance",
                table: "despatches",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("finance", "despatches");
            migrationBuilder.EnableCompanyRls("finance", "despatch_lines");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "despatch_lines",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "despatches",
                schema: "finance");
        }
    }
}
