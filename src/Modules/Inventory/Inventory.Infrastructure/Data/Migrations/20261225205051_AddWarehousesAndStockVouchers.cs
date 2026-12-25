using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehousesAndStockVouchers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_SourceType_SourceId_Prod~",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.AddColumn<decimal>(
                name: "BalanceAfter",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CounterWarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReasonCode",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VoucherId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DefaultWarehouseId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "stock_voucher_sequences",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    LastValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_voucher_sequences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "warehouses",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    District = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AddressLine = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    ManagerName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    UseLocations = table.Column<bool>(type: "boolean", nullable: false),
                    AllowNegativeStock = table.Column<bool>(type: "boolean", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "stock_vouchers",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    VoucherNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    VoucherType = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetWarehouseId = table.Column<Guid>(type: "uuid", nullable: true),
                    AutoReceive = table.Column<bool>(type: "boolean", nullable: false),
                    VoucherDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ReferenceDocument = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DispatchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_vouchers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stock_vouchers_warehouses_TargetWarehouseId",
                        column: x => x.TargetWarehouseId,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_vouchers_warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "warehouse_stocks",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    OnHandQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReservedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InTransitInQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MinStockLevel = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaxStockLevel = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    AverageUnitCost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouse_stocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_warehouse_stocks_products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "inventory",
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warehouse_stocks_warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_voucher_lines",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockVoucherId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReceivedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    UnitCost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_voucher_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stock_voucher_lines_stock_vouchers_StockVoucherId",
                        column: x => x.StockVoucherId,
                        principalSchema: "inventory",
                        principalTable: "stock_vouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create unique indexes needed by the backfill ON CONFLICT clauses before running SQL.
            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId" },
                unique: true,
                filter: "\"IsDefault\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId_Code",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_WarehouseId_ProductId",
                schema: "inventory",
                table: "warehouse_stocks",
                columns: new[] { "TenantId", "CompanyId", "WarehouseId", "ProductId" },
                unique: true);

            // Backfill default warehouses and warehouse balances before enforcing NOT NULL and unique indexes.
            migrationBuilder.Sql("""
                INSERT INTO inventory.warehouses (
                    "Id", "TenantId", "CompanyId", "Code", "Name", "Type",
                    "IsDefault", "UseLocations", "IsActive", "CreatedAt", "UpdatedAt"
                )
                SELECT
                    gen_random_uuid(), src."TenantId", src."CompanyId", 'MERKEZ', 'Ana Depo', 0,
                    true, false, true, NOW(), NOW()
                FROM (
                    SELECT "TenantId", "CompanyId" FROM inventory.products
                    UNION
                    SELECT "TenantId", "CompanyId" FROM inventory.stock_movements
                    UNION
                    SELECT "TenantId", "CompanyId" FROM inventory.serial_inventories
                    UNION
                    SELECT "TenantId", "CompanyId" FROM inventory.stock_documents
                ) src
                WHERE NOT EXISTS (
                    SELECT 1 FROM inventory.warehouses w
                    WHERE w."TenantId" = src."TenantId" AND w."CompanyId" = src."CompanyId"
                );

                UPDATE inventory.stock_movements sm
                SET "WarehouseId" = w."Id"
                FROM inventory.warehouses w
                WHERE sm."WarehouseId" IS NULL
                  AND w."TenantId" = sm."TenantId"
                  AND w."CompanyId" = sm."CompanyId"
                  AND w."IsDefault" = true;

                UPDATE inventory.serial_inventories si
                SET "WarehouseId" = w."Id"
                FROM inventory.warehouses w
                WHERE si."WarehouseId" IS NULL
                  AND w."TenantId" = si."TenantId"
                  AND w."CompanyId" = si."CompanyId"
                  AND w."IsDefault" = true;

                INSERT INTO inventory.warehouse_stocks (
                    "Id", "TenantId", "CompanyId", "WarehouseId", "ProductId",
                    "OnHandQuantity", "ReservedQuantity", "InTransitInQuantity",
                    "AverageUnitCost", "UpdatedAt"
                )
                SELECT
                    gen_random_uuid(), p."TenantId", p."CompanyId", w."Id", p."Id",
                    p."StockQuantity", 0, 0,
                    p."PurchasePrice", NOW()
                FROM inventory.products p
                INNER JOIN inventory.warehouses w
                    ON w."TenantId" = p."TenantId"
                   AND w."CompanyId" = p."CompanyId"
                   AND w."IsDefault" = true
                WHERE p."ProductType" = 0
                  AND (
                      p."StockQuantity" <> 0
                      OR EXISTS (
                          SELECT 1 FROM inventory.stock_movements sm
                          WHERE sm."TenantId" = p."TenantId"
                            AND sm."CompanyId" = p."CompanyId"
                            AND sm."ProductId" = p."Id"
                      )
                  )
                ON CONFLICT ("TenantId", "CompanyId", "WarehouseId", "ProductId") DO NOTHING;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_SourceType_SourceId_Ware~",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "SourceType", "SourceId", "WarehouseId", "ProductId" },
                unique: true,
                filter: "\"SourceId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_VoucherId",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "VoucherId" },
                filter: "\"VoucherId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_WarehouseId_ProductId_Mo~",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "WarehouseId", "ProductId", "MovedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_serial_inventories_TenantId_CompanyId_WarehouseId_ProductId",
                schema: "inventory",
                table: "serial_inventories",
                columns: new[] { "TenantId", "CompanyId", "WarehouseId", "ProductId" },
                filter: "\"WarehouseId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_voucher_lines_StockVoucherId",
                schema: "inventory",
                table: "stock_voucher_lines",
                column: "StockVoucherId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_voucher_lines_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_voucher_lines",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_voucher_lines_TenantId_CompanyId_StockVoucherId_LineN~",
                schema: "inventory",
                table: "stock_voucher_lines",
                columns: new[] { "TenantId", "CompanyId", "StockVoucherId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_voucher_sequences_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_voucher_sequences",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_voucher_sequences_TenantId_CompanyId_Prefix_Year",
                schema: "inventory",
                table: "stock_voucher_sequences",
                columns: new[] { "TenantId", "CompanyId", "Prefix", "Year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_TargetWarehouseId",
                schema: "inventory",
                table: "stock_vouchers",
                column: "TargetWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_vouchers",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_Status_VoucherDate",
                schema: "inventory",
                table: "stock_vouchers",
                columns: new[] { "TenantId", "CompanyId", "Status", "VoucherDate" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_VoucherNumber",
                schema: "inventory",
                table: "stock_vouchers",
                columns: new[] { "TenantId", "CompanyId", "VoucherNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_WarehouseId",
                schema: "inventory",
                table: "stock_vouchers",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_ProductId",
                schema: "inventory",
                table: "warehouse_stocks",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouse_stocks",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_ProductId",
                schema: "inventory",
                table: "warehouse_stocks",
                columns: new[] { "TenantId", "CompanyId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_WarehouseId",
                schema: "inventory",
                table: "warehouse_stocks",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("inventory", "warehouses");
            migrationBuilder.EnableCompanyRls("inventory", "warehouse_stocks");
            migrationBuilder.EnableCompanyRls("inventory", "stock_vouchers");
            migrationBuilder.EnableCompanyRls("inventory", "stock_voucher_lines");
            migrationBuilder.EnableCompanyRls("inventory", "stock_voucher_sequences");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_voucher_lines",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "stock_voucher_sequences",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "warehouse_stocks",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "stock_vouchers",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "warehouses",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_SourceType_SourceId_Ware~",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_VoucherId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_WarehouseId_ProductId_Mo~",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_serial_inventories_TenantId_CompanyId_WarehouseId_ProductId",
                schema: "inventory",
                table: "serial_inventories");

            migrationBuilder.DropColumn(
                name: "BalanceAfter",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "CounterWarehouseId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "ReasonCode",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "VoucherId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "DefaultWarehouseId",
                schema: "inventory",
                table: "stock_documents");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                schema: "inventory",
                table: "serial_inventories");

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_SourceType_SourceId_Prod~",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "SourceType", "SourceId", "ProductId" },
                unique: true,
                filter: "\"SourceId\" IS NOT NULL");
        }
    }
}
