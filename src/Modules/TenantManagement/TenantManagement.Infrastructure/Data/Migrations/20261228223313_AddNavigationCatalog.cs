using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNavigationCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "navigation_groups",
                schema: "master",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Modül grubunun benzersiz teknik anahtarı (birincil anahtar; örn. finance, sales_documents)."),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Modül grubunun ERP menüsünde görünen Türkçe başlığı."),
                    Icon = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true, comment: "Arayüzde kullanılan ikon tanımlayıcısı (örn. wallet, package)."),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false, comment: "Yan menüde üstten alta sıralama önceliği (küçükten büyüğe)."),
                    IsVisible = table.Column<bool>(type: "boolean", nullable: false, comment: "Modül grubunun küresel olarak görünür olup olmadığı (false ise tüm kiracılarda gizlenir)."),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC)."),
                    UpdatedBy = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Kaydı son güncelleyen yönetici e-posta/kimlik bilgisi.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_navigation_groups", x => x.Key);
                },
                comment: "Platform genelindeki ERP yan menü üst modül gruplarının küresel kataloğu (örn. Finans, Satış & Belgeler, Stok & Depo).");

            migrationBuilder.CreateTable(
                name: "navigation_modules",
                schema: "master",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Alt modülün benzersiz teknik anahtarı (birincil anahtar; örn. documents.despatches, finance.accounts)."),
                    GroupKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Alt modülün varsayılan olarak bağlı olduğu üst menü grubu anahtarı (master.navigation_groups.Key referansı)."),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Alt modülün ERP menüsünde görünen Türkçe başlığı."),
                    Route = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Arayüz yönlendirme (SPA route) yolu (örn. /app/despatches)."),
                    Icon = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true, comment: "Arayüzde kullanılan ikon tanımlayıcısı."),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false, comment: "Üst grup içindeki sıralama önceliği (küçükten büyüğe)."),
                    IsVisible = table.Column<bool>(type: "boolean", nullable: false, comment: "Alt modülün küresel varsayılan görünürlük durumu."),
                    RequiredFeatureKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Menü öğesinin görünmesi için kiracıda açık olması gereken lisanslı özellik anahtarı; NULL ise her planda açıktır."),
                    RequiredPermission = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Menü öğesinin görünmesi için kullanıcının sahip olması gereken yetki kodu; NULL ise tüm kiracı kullanıcıları görebilir."),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC)."),
                    UpdatedBy = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Kaydı son güncelleyen yönetici e-posta/kimlik bilgisi.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_navigation_modules", x => x.Key);
                    table.ForeignKey(
                        name: "FK_navigation_modules_navigation_groups_GroupKey",
                        column: x => x.GroupKey,
                        principalSchema: "master",
                        principalTable: "navigation_groups",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "ERP yan menüsündeki alt modül (ekran/sayfa) öğelerinin küresel kataloğu; bağlı olduğu grup, sıra, görünürlük, lisans ve yetki gereksinimlerini tutar.");

            migrationBuilder.CreateTable(
                name: "tenant_navigation_overrides",
                schema: "master",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Geçersiz kılmanın ait olduğu kiracı kimliği (master.tenants.Id referansı)."),
                    ModuleKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Geçersiz kılınan alt modül anahtarı (master.navigation_modules.Key referansı)."),
                    IsVisible = table.Column<bool>(type: "boolean", nullable: true, comment: "Kiracıya özel görünürlük geçersiz kılması; NULL ise küresel katalog değeri kullanılır."),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: true, comment: "Kiracıya özel sıralama geçersiz kılması; NULL ise küresel katalog değeri kullanılır."),
                    GroupKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Kiracıya özel üst grup taşıma anahtarı; NULL ise küresel katalog grubu kullanılır."),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC)."),
                    UpdatedBy = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Kaydı son güncelleyen yönetici e-posta/kimlik bilgisi.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_navigation_overrides", x => new { x.TenantId, x.ModuleKey });
                    table.ForeignKey(
                        name: "FK_tenant_navigation_overrides_navigation_modules_ModuleKey",
                        column: x => x.ModuleKey,
                        principalSchema: "master",
                        principalTable: "navigation_modules",
                        principalColumn: "Key",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tenant_navigation_overrides_tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "master",
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Küresel ERP menü kataloğunun belirli bir kiracı için geçersiz kılınan (görünürlük, sıra veya üst grup) sapma kayıtları.");

            migrationBuilder.CreateIndex(
                name: "IX_navigation_groups_DisplayOrder",
                schema: "master",
                table: "navigation_groups",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_navigation_modules_GroupKey_DisplayOrder",
                schema: "master",
                table: "navigation_modules",
                columns: new[] { "GroupKey", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_navigation_overrides_ModuleKey",
                schema: "master",
                table: "tenant_navigation_overrides",
                column: "ModuleKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tenant_navigation_overrides",
                schema: "master");

            migrationBuilder.DropTable(
                name: "navigation_modules",
                schema: "master");

            migrationBuilder.DropTable(
                name: "navigation_groups",
                schema: "master");
        }
    }
}
