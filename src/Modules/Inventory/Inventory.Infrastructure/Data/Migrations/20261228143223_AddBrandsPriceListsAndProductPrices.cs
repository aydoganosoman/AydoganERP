using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBrandsPriceListsAndProductPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BrandId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: true,
                comment: "Bağlı merkezi marka kataloğu kimliği (inventory.brands.Id referansı).");

            migrationBuilder.CreateTable(
                name: "brands",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Marka adı (şirket içinde benzersiz)."),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "Opsiyonel marka kodu (şirket içinde benzersiz)."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "Markanın aktif/seçilebilir olup olmadığı."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brands", x => x.Id);
                },
                comment: "Şirket bazlı merkezi ürün markaları kataloğu; tüm kullanıcılar arasında ortak kullanılır ve ürün kartlarından referans verilir.");

            migrationBuilder.CreateTable(
                name: "price_lists",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Fiyat listesi kodu (şirket içinde benzersiz)."),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Fiyat listesi adı."),
                    Direction = table.Column<int>(type: "integer", nullable: false, comment: "Fiyat yönü (0: Satış / Sales, 1: Alış / Purchase)."),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, comment: "Varsayılan para birimi ISO 4217 kodu."),
                    PriceIncludesVat = table.Column<bool>(type: "boolean", nullable: false, comment: "Fiyatlara KDV dahil olup olmadığı."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "Kendi yön ve para biriminde varsayılan fiyat listesi olup olmadığı."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "Fiyat listesinin aktif olup olmadığı."),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, comment: "Listeleme sıralama numarası."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_lists", x => x.Id);
                },
                comment: "Şirket bazlı adlandırılmış fiyat listesi tanımları (örn. Perakende, Toptan, Bayi).");

            migrationBuilder.CreateTable(
                name: "product_prices",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı ürün kimliği (inventory.products.Id)."),
                    ProductUnitId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Bağlı ürün birimi kimliği (inventory.product_units.Id); NULL ise ana birimi temsil eder."),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, comment: "Fiyatın geçerli olduğu ölçü birimi kodu."),
                    PriceListId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Bağlı fiyat listesi tanımı (inventory.price_lists.Id); liste silinirse NULL olur."),
                    PriceName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Fiyat adı (örn. Perakende, Toptan, Bayi)."),
                    Direction = table.Column<int>(type: "integer", nullable: false, comment: "Fiyat yönü (0: Satış / Sales, 1: Alış / Purchase)."),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "Birim fiyat tutarı (4 ondalık hassasiyet)."),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, comment: "Fiyat para birimi ISO 4217 kodu."),
                    PriceIncludesVat = table.Column<bool>(type: "boolean", nullable: false, comment: "Fiyat tutarının KDV dahil olup olmadığı."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "Aynı birim, yön ve para biriminde varsayılan fiyat olup olmadığı."),
                    MinQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true, comment: "Bu fiyatın geçerli olması için opsiyonel minimum miktar."),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true, comment: "Opsiyonel geçerlilik başlangıç tarihi."),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true, comment: "Opsiyonel geçerlilik bitiş tarihi.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_prices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_prices_price_lists_PriceListId",
                        column: x => x.PriceListId,
                        principalSchema: "inventory",
                        principalTable: "price_lists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_product_prices_product_units_ProductUnitId",
                        column: x => x.ProductUnitId,
                        principalSchema: "inventory",
                        principalTable: "product_units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_prices_products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "inventory",
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Ürün ve ölçü birimi bazında birden fazla adlandırılmış satış/alış fiyatı satırı.");

            migrationBuilder.CreateIndex(
                name: "IX_products_BrandId",
                schema: "inventory",
                table: "products",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_products_TenantId_CompanyId_BrandId",
                schema: "inventory",
                table: "products",
                columns: new[] { "TenantId", "CompanyId", "BrandId" });

            migrationBuilder.CreateIndex(
                name: "IX_brands_TenantId_CompanyId_Code",
                schema: "inventory",
                table: "brands",
                columns: new[] { "TenantId", "CompanyId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_brands_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "brands",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_brands_TenantId_CompanyId_Name",
                schema: "inventory",
                table: "brands",
                columns: new[] { "TenantId", "CompanyId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_TenantId_CompanyId_Code",
                schema: "inventory",
                table: "price_lists",
                columns: new[] { "TenantId", "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_TenantId_CompanyId_Direction_Currency",
                schema: "inventory",
                table: "price_lists",
                columns: new[] { "TenantId", "CompanyId", "Direction", "Currency" },
                unique: true,
                filter: "\"IsDefault\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_TenantId_CompanyId_Direction_SortOrder",
                schema: "inventory",
                table: "price_lists",
                columns: new[] { "TenantId", "CompanyId", "Direction", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "price_lists",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_PriceListId",
                schema: "inventory",
                table: "product_prices",
                column: "PriceListId");

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_ProductId",
                schema: "inventory",
                table: "product_prices",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_ProductUnitId",
                schema: "inventory",
                table: "product_prices",
                column: "ProductUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "product_prices",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_TenantId_CompanyId_PriceListId",
                schema: "inventory",
                table: "product_prices",
                columns: new[] { "TenantId", "CompanyId", "PriceListId" });

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_TenantId_CompanyId_ProductId_Direction_UnitC~",
                schema: "inventory",
                table: "product_prices",
                columns: new[] { "TenantId", "CompanyId", "ProductId", "Direction", "UnitCode" });

            migrationBuilder.AddForeignKey(
                name: "FK_products_brands_BrandId",
                schema: "inventory",
                table: "products",
                column: "BrandId",
                principalSchema: "inventory",
                principalTable: "brands",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.EnableCompanyRls("inventory", "brands");
            migrationBuilder.EnableCompanyRls("inventory", "price_lists");
            migrationBuilder.EnableCompanyRls("inventory", "product_prices");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_products_brands_BrandId",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropTable(
                name: "brands",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "product_prices",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "price_lists",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "IX_products_BrandId",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_products_TenantId_CompanyId_BrandId",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "BrandId",
                schema: "inventory",
                table: "products");
        }
    }
}
