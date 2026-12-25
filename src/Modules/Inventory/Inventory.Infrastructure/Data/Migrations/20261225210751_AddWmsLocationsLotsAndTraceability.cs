using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWmsLocationsLotsAndTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LotNumber",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SerialNumbers",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "TargetLocationId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LotId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SerialNumber",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LotId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "warehouse_locations",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentLocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Barcode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    IsPickable = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouse_locations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_warehouse_locations_warehouse_locations_ParentLocationId",
                        column: x => x.ParentLocationId,
                        principalSchema: "inventory",
                        principalTable: "warehouse_locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_warehouse_locations_warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_lots",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    LotNumber = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ManufactureDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OnHandQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReservedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsQuarantined = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_lots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stock_lots_products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "inventory",
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_stock_lots_warehouse_locations_LocationId",
                        column: x => x.LocationId,
                        principalSchema: "inventory",
                        principalTable: "warehouse_locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_stock_lots_warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_LotId",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "LotId" },
                filter: "\"LotId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_LocationId",
                schema: "inventory",
                table: "stock_lots",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_ProductId",
                schema: "inventory",
                table: "stock_lots",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_lots",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_TenantId_CompanyId_ProductId_ExpiryDate",
                schema: "inventory",
                table: "stock_lots",
                columns: new[] { "TenantId", "CompanyId", "ProductId", "ExpiryDate" },
                filter: "\"ExpiryDate\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_TenantId_CompanyId_WarehouseId_ProductId_LotNumb~",
                schema: "inventory",
                table: "stock_lots",
                columns: new[] { "TenantId", "CompanyId", "WarehouseId", "ProductId", "LotNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_WarehouseId",
                schema: "inventory",
                table: "stock_lots",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_ParentLocationId",
                schema: "inventory",
                table: "warehouse_locations",
                column: "ParentLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_Barcode",
                schema: "inventory",
                table: "warehouse_locations",
                columns: new[] { "TenantId", "CompanyId", "Barcode" },
                unique: true,
                filter: "\"Barcode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouse_locations",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_WarehouseId_Code",
                schema: "inventory",
                table: "warehouse_locations",
                columns: new[] { "TenantId", "CompanyId", "WarehouseId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_WarehouseId",
                schema: "inventory",
                table: "warehouse_locations",
                column: "WarehouseId");

            migrationBuilder.EnableCompanyRls("inventory", "warehouse_locations");
            migrationBuilder.EnableCompanyRls("inventory", "stock_lots");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_lots",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "warehouse_locations",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_LotId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "ExpiryDate",
                schema: "inventory",
                table: "stock_voucher_lines");

            migrationBuilder.DropColumn(
                name: "LocationId",
                schema: "inventory",
                table: "stock_voucher_lines");

            migrationBuilder.DropColumn(
                name: "LotNumber",
                schema: "inventory",
                table: "stock_voucher_lines");

            migrationBuilder.DropColumn(
                name: "SerialNumbers",
                schema: "inventory",
                table: "stock_voucher_lines");

            migrationBuilder.DropColumn(
                name: "TargetLocationId",
                schema: "inventory",
                table: "stock_voucher_lines");

            migrationBuilder.DropColumn(
                name: "LocationId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "LotId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "SerialNumber",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "LocationId",
                schema: "inventory",
                table: "serial_inventories");

            migrationBuilder.DropColumn(
                name: "LotId",
                schema: "inventory",
                table: "serial_inventories");
        }
    }
}
