using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchScopeToInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_warehouses_TenantId_CompanyId",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropIndex(
                name: "IX_warehouses_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouse_stocks");

            migrationBuilder.DropIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouse_locations");

            migrationBuilder.DropIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_stock_reservations_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_reservations");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_stock_lots_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_lots");

            migrationBuilder.DropIndex(
                name: "IX_stock_documents_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_documents");

            migrationBuilder.DropIndex(
                name: "IX_stock_counts_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_counts");

            migrationBuilder.DropIndex(
                name: "IX_serial_inventories_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "serial_inventories");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "TargetBranchId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: true,
                comment: "Şubeler arası transfer işlemlerinde hedef şube kimliği.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            var branchTables = new[]
            {
                "warehouses", "warehouse_stocks", "warehouse_locations", "stock_vouchers",
                "stock_reservations", "stock_movements", "stock_lots", "stock_documents",
                "stock_counts", "serial_inventories"
            };
            foreach (var table in branchTables)
            {
                migrationBuilder.Sql(
                    $"UPDATE inventory.\"{table}\" SET \"BranchId\" = md5('aydogan-default-branch:' || \"CompanyId\"::text)::uuid WHERE \"BranchId\" IS NULL;");
                migrationBuilder.AlterColumn<Guid>(
                    name: "BranchId",
                    schema: "inventory",
                    table: table,
                    type: "uuid",
                    nullable: false,
                    oldClrType: typeof(Guid),
                    oldType: "uuid",
                    oldNullable: true,
                    comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");
            }

            migrationBuilder.CreateTable(
                name: "branch_snapshots",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Şube kodu (master.branches.Code kopyası)."),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Şube adı (master.branches.Name kopyası)."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "Şirketin varsayılan şubesi olup olmadığı."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "Şubenin aktif olup olmadığı."),
                    Version = table.Column<long>(type: "bigint", nullable: false, comment: "Eski olayların yeni veriyi ezmesini önleyen sürüm numarası."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_snapshots", x => x.Id);
                },
                comment: "TenantManagement şube kartlarının Inventory modülündeki eventual read-model kopyası (sıralama/filtreleme için).");

            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId_BranchId",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId", "BranchId" },
                unique: true,
                filter: "\"IsDefault\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "warehouse_stocks",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "warehouse_locations",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_vouchers",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_reservations_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_reservations",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_lots",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_documents_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_documents",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_counts_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_counts",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_serial_inventories_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "serial_inventories",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_snapshots_TenantId_CompanyId_Code",
                schema: "inventory",
                table: "branch_snapshots",
                columns: new[] { "TenantId", "CompanyId", "Code" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_snapshots_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "branch_snapshots",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("inventory", "branch_snapshots");
            foreach (var table in new[]
            {
                "warehouses", "warehouse_stocks", "warehouse_locations", "stock_reservations",
                "stock_movements", "stock_lots", "stock_documents", "stock_counts", "serial_inventories"
            })
            {
                migrationBuilder.ReplaceRlsPolicyWithBranch("inventory", table);
            }
            migrationBuilder.ReplaceRlsPolicyWithCrossBranch("inventory", "stock_vouchers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[]
            {
                "warehouses", "warehouse_stocks", "warehouse_locations", "stock_vouchers",
                "stock_reservations", "stock_movements", "stock_lots", "stock_documents",
                "stock_counts", "serial_inventories"
            })
            {
                migrationBuilder.ReplaceRlsPolicyWithCompany("inventory", table);
            }

            migrationBuilder.DropTable(
                name: "branch_snapshots",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "IX_warehouses_TenantId_CompanyId_BranchId",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropIndex(
                name: "IX_warehouses_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "warehouse_stocks");

            migrationBuilder.DropIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "warehouse_locations");

            migrationBuilder.DropIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_stock_reservations_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_reservations");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_stock_lots_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_lots");

            migrationBuilder.DropIndex(
                name: "IX_stock_documents_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_documents");

            migrationBuilder.DropIndex(
                name: "IX_stock_counts_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "stock_counts");

            migrationBuilder.DropIndex(
                name: "IX_serial_inventories_TenantId_CompanyId_BranchId_Id",
                schema: "inventory",
                table: "serial_inventories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "warehouse_stocks");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "warehouse_locations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "stock_vouchers");

            migrationBuilder.DropColumn(
                name: "TargetBranchId",
                schema: "inventory",
                table: "stock_vouchers");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "stock_reservations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "stock_lots");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "stock_documents");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "stock_counts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "inventory",
                table: "serial_inventories");

            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId" },
                unique: true,
                filter: "\"IsDefault\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_warehouses_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouses",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_stocks_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouse_stocks",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_locations_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "warehouse_locations",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_vouchers_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_vouchers",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_reservations_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_reservations",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_lots_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_lots",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_documents_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_documents",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_counts_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "stock_counts",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_serial_inventories_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "serial_inventories",
                columns: new[] { "TenantId", "CompanyId", "Id" });
        }
    }
}
