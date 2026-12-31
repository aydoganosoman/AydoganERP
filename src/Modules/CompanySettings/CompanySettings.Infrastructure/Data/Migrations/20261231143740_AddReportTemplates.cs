using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReportTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "report_templates",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Rapor/baskı şablonu tekil kimliği."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Opsiyonel şube kimliği (null ise şirket geneli paylaşılan şablon)."),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Opsiyonel şablon kısa kodu."),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Şablonun görünen adı."),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Şablona ilişkin isteğe bağlı açıklama."),
                    DocumentType = table.Column<int>(type: "integer", nullable: false, comment: "Belge veya etiket türü (0..14 ReportDocumentType enum değerleri)."),
                    PaperSize = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, comment: "Kağıt boyutu etiketi (örn. A4, A5, Custom)."),
                    WidthMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false, comment: "Sayfa veya etiket genişliği (mm)."),
                    HeightMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false, comment: "Sayfa veya etiket yüksekliği (mm)."),
                    Orientation = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, comment: "Sayfa yönelimi (portrait veya landscape)."),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false, defaultValue: 1, comment: "Şablon JSON şema sürümü."),
                    TemplateJson = table.Column<string>(type: "jsonb", nullable: false, comment: "@aydogan/report uyumlu tam şablon tasarım JSON içeriği (jsonb)."),
                    IsSystem = table.Column<bool>(type: "boolean", nullable: false, comment: "Standart sistem kopyası olup olmadığı (true ise doğrudan düzenlenemez ve silinemez)."),
                    SourceSystemTemplateId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Sistem şablonundan üretildiyse kaynak system_report_templates.Id referansı."),
                    ClonedFromTemplateId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Başka bir şablondan çoğaltıldıysa kaynak report_templates.Id referansı."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "İlgili belge türü ve kapsam için varsayılan tasarım olup olmadığı."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "Şablonun aktif/kullanılabilir olup olmadığı."),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0, comment: "Listeleme sıralama numarası."),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1, comment: "İyimser eşzamanlılık (optimistic concurrency) ve revizyon sürüm numarası."),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Tasarımı oluşturan kullanıcı kimliği."),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Tasarımı son güncelleyen kullanıcı kimliği."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_templates", x => x.Id);
                },
                comment: "Şirket ve opsiyonel şube bazlı baskı ve rapor tasarımları (sistem kopyaları ve özelleştirilebilir kullanıcı tasarımları).");

            migrationBuilder.CreateTable(
                name: "system_report_templates",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Sistem rapor şablonu tekil kimliği."),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Benzersiz büyük harf sistem şablon kodu (örn. STD_SALES_INVOICE_A4)."),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Sistem şablonunun görünen adı."),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Şablonun kullanım amacına ilişkin açıklama."),
                    DocumentType = table.Column<int>(type: "integer", nullable: false, comment: "Belge veya etiket türü (0..14 ReportDocumentType enum değerleri)."),
                    PaperSize = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, comment: "Kağıt boyutu etiketi (örn. A4, A5, Custom)."),
                    WidthMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false, comment: "Sayfa veya etiket genişliği (mm)."),
                    HeightMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false, comment: "Sayfa veya etiket yüksekliği (mm)."),
                    Orientation = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, comment: "Sayfa yönelimi (portrait veya landscape)."),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false, defaultValue: 1, comment: "Şablon JSON şema sürümü."),
                    TemplateJson = table.Column<string>(type: "jsonb", nullable: false, comment: "@aydogan/report uyumlu tam şablon tasarım JSON içeriği (jsonb)."),
                    IsDefaultForType = table.Column<bool>(type: "boolean", nullable: false, comment: "İlgili belge türü için yeni şirketlerde varsayılan olarak atanıp atanmayacağı."),
                    SeedOnTenantCreate = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "Yeni kiracı/şirket açılışında otomatik kopyalanıp kopyalanmayacağı."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "Sistem şablonunun aktif/dağıtılabilir olup olmadığı."),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0, comment: "Listeleme sıralama numarası."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_report_templates", x => x.Id);
                },
                comment: "Tüm kiracı ve şirketlere dağıtılabilen standart baskı ve rapor şablonlarının küresel ana kataloğu.");

            migrationBuilder.InsertData(
                schema: "company_settings",
                table: "system_report_templates",
                columns: new[] { "Id", "Code", "CreatedAtUtc", "Description", "DocumentType", "HeightMm", "IsActive", "IsDefaultForType", "Name", "Orientation", "PaperSize", "SchemaVersion", "SeedOnTenantCreate", "SortOrder", "TemplateJson", "UpdatedAtUtc", "WidthMm" },
                values: new object[,]
                {
                    { new Guid("a1000001-0000-4000-8000-000000000001"), "STD_SALES_INVOICE_A4", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "A4 dikey satış faturası standart baskı tasarımı.", 0, 297m, true, true, "Standart Satış Faturası (A4)", "portrait", "A4", 1, true, 10, "{\"id\":\"a1000001-0000-4000-8000-000000000001\",\"name\":\"Standart Sat\\u0131\\u015F Faturas\\u0131 (A4)\",\"version\":1,\"pageSettings\":{\"size\":\"A4\",\"widthMm\":210,\"heightMm\":297,\"orientation\":\"portrait\",\"marginsMm\":{\"top\":10,\"right\":10,\"bottom\":10,\"left\":10}},\"dataSources\":[],\"parameters\":[],\"bands\":[{\"id\":\"pageHeader\",\"type\":\"pageHeader\",\"heightMm\":28,\"elements\":[{\"id\":\"title\",\"type\":\"text\",\"xMm\":0,\"yMm\":4,\"widthMm\":190,\"heightMm\":10,\"content\":\"SATI\\u015E FATURASI\",\"style\":{\"fontSize\":14,\"fontWeight\":\"bold\"}}]},{\"id\":\"detail\",\"type\":\"detail\",\"heightMm\":10,\"elements\":[]},{\"id\":\"pageFooter\",\"type\":\"pageFooter\",\"heightMm\":14,\"elements\":[]}]}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 210m },
                    { new Guid("a1000001-0000-4000-8000-000000000002"), "STD_DESPATCH_A4", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "A4 dikey sevk irsaliyesi standart baskı tasarımı.", 2, 297m, true, true, "Standart Sevk İrsaliyesi (A4)", "portrait", "A4", 1, true, 20, "{\"id\":\"a1000001-0000-4000-8000-000000000002\",\"name\":\"Standart Sevk \\u0130rsaliyesi (A4)\",\"version\":1,\"pageSettings\":{\"size\":\"A4\",\"widthMm\":210,\"heightMm\":297,\"orientation\":\"portrait\",\"marginsMm\":{\"top\":10,\"right\":10,\"bottom\":10,\"left\":10}},\"dataSources\":[],\"parameters\":[],\"bands\":[{\"id\":\"pageHeader\",\"type\":\"pageHeader\",\"heightMm\":28,\"elements\":[{\"id\":\"title\",\"type\":\"text\",\"xMm\":0,\"yMm\":4,\"widthMm\":190,\"heightMm\":10,\"content\":\"SEVK \\u0130RSAL\\u0130YES\\u0130\",\"style\":{\"fontSize\":14,\"fontWeight\":\"bold\"}}]},{\"id\":\"detail\",\"type\":\"detail\",\"heightMm\":10,\"elements\":[]},{\"id\":\"pageFooter\",\"type\":\"pageFooter\",\"heightMm\":14,\"elements\":[]}]}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 210m },
                    { new Guid("a1000001-0000-4000-8000-000000000003"), "STD_COLLECTION_RECEIPT_A5", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "A5 yatay tahsilat makbuzu standart baskı tasarımı.", 3, 148m, true, true, "Standart Tahsilat Makbuzu (A5)", "landscape", "A5", 1, true, 30, "{\"id\":\"a1000001-0000-4000-8000-000000000003\",\"name\":\"Standart Tahsilat Makbuzu (A5)\",\"version\":1,\"pageSettings\":{\"size\":\"A5\",\"widthMm\":210,\"heightMm\":148,\"orientation\":\"landscape\",\"marginsMm\":{\"top\":10,\"right\":10,\"bottom\":10,\"left\":10}},\"dataSources\":[],\"parameters\":[],\"bands\":[{\"id\":\"pageHeader\",\"type\":\"pageHeader\",\"heightMm\":28,\"elements\":[{\"id\":\"title\",\"type\":\"text\",\"xMm\":0,\"yMm\":4,\"widthMm\":190,\"heightMm\":10,\"content\":\"TAHS\\u0130LAT MAKBUZU\",\"style\":{\"fontSize\":14,\"fontWeight\":\"bold\"}}]},{\"id\":\"detail\",\"type\":\"detail\",\"heightMm\":10,\"elements\":[]},{\"id\":\"pageFooter\",\"type\":\"pageFooter\",\"heightMm\":14,\"elements\":[]}]}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 210m },
                    { new Guid("a1000001-0000-4000-8000-000000000004"), "STD_CUSTOMER_STATEMENT_A4", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "A4 dikey cari hesap ekstresi standart baskı tasarımı.", 5, 297m, true, true, "Standart Cari Ekstre (A4)", "portrait", "A4", 1, true, 40, "{\"id\":\"a1000001-0000-4000-8000-000000000004\",\"name\":\"Standart Cari Ekstre (A4)\",\"version\":1,\"pageSettings\":{\"size\":\"A4\",\"widthMm\":210,\"heightMm\":297,\"orientation\":\"portrait\",\"marginsMm\":{\"top\":10,\"right\":10,\"bottom\":10,\"left\":10}},\"dataSources\":[],\"parameters\":[],\"bands\":[{\"id\":\"pageHeader\",\"type\":\"pageHeader\",\"heightMm\":28,\"elements\":[{\"id\":\"title\",\"type\":\"text\",\"xMm\":0,\"yMm\":4,\"widthMm\":190,\"heightMm\":10,\"content\":\"CAR\\u0130 HESAP EKSTRES\\u0130\",\"style\":{\"fontSize\":14,\"fontWeight\":\"bold\"}}]},{\"id\":\"detail\",\"type\":\"detail\",\"heightMm\":10,\"elements\":[]},{\"id\":\"pageFooter\",\"type\":\"pageFooter\",\"heightMm\":14,\"elements\":[]}]}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 210m },
                    { new Guid("a1000001-0000-4000-8000-000000000005"), "STD_PRODUCT_BARCODE_60X40", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "60x40 mm yatay termal ürün barkod etiketi tasarımı.", 6, 40m, true, true, "Standart Ürün Barkod Etiketi (60x40)", "landscape", "Custom", 1, true, 50, "{\"id\":\"a1000001-0000-4000-8000-000000000005\",\"name\":\"Standart \\u00DCr\\u00FCn Barkod Etiketi (60x40)\",\"version\":1,\"pageSettings\":{\"size\":\"Custom\",\"widthMm\":60,\"heightMm\":40,\"orientation\":\"landscape\",\"marginsMm\":{\"top\":2,\"right\":2,\"bottom\":2,\"left\":2}},\"dataSources\":[],\"parameters\":[],\"bands\":[{\"id\":\"detail\",\"type\":\"detail\",\"heightMm\":36,\"elements\":[{\"id\":\"productName\",\"type\":\"text\",\"xMm\":2,\"yMm\":2,\"widthMm\":52,\"heightMm\":8,\"content\":\"{{product.name}}\",\"style\":{\"fontSize\":9,\"fontWeight\":\"bold\"}},{\"id\":\"barcode\",\"type\":\"barcode\",\"xMm\":2,\"yMm\":12,\"widthMm\":52,\"heightMm\":16,\"content\":\"{{product.barcode}}\",\"barcodeType\":\"EAN13\"},{\"id\":\"price\",\"type\":\"text\",\"xMm\":2,\"yMm\":29,\"widthMm\":52,\"heightMm\":6,\"content\":\"{{product.price}}\",\"style\":{\"fontSize\":10,\"fontWeight\":\"bold\",\"align\":\"right\"}}]}]}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 60m },
                    { new Guid("a1000001-0000-4000-8000-000000000006"), "STD_SHELF_LABEL_80X40", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "80x40 mm yatay raf fiyat etiketi tasarımı.", 7, 40m, true, true, "Standart Raf Etiketi (80x40)", "landscape", "Custom", 1, true, 60, "{\"id\":\"a1000001-0000-4000-8000-000000000006\",\"name\":\"Standart Raf Etiketi (80x40)\",\"version\":1,\"pageSettings\":{\"size\":\"Custom\",\"widthMm\":80,\"heightMm\":40,\"orientation\":\"landscape\",\"marginsMm\":{\"top\":2,\"right\":2,\"bottom\":2,\"left\":2}},\"dataSources\":[],\"parameters\":[],\"bands\":[{\"id\":\"detail\",\"type\":\"detail\",\"heightMm\":36,\"elements\":[{\"id\":\"productName\",\"type\":\"text\",\"xMm\":2,\"yMm\":2,\"widthMm\":72,\"heightMm\":10,\"content\":\"{{product.name}}\",\"style\":{\"fontSize\":11,\"fontWeight\":\"bold\"}},{\"id\":\"price\",\"type\":\"text\",\"xMm\":2,\"yMm\":14,\"widthMm\":72,\"heightMm\":12,\"content\":\"{{product.price}}\",\"style\":{\"fontSize\":18,\"fontWeight\":\"bold\",\"align\":\"right\"}},{\"id\":\"barcode\",\"type\":\"barcode\",\"xMm\":2,\"yMm\":27,\"widthMm\":46,\"heightMm\":8,\"content\":\"{{product.barcode}}\",\"barcodeType\":\"EAN13\"}]}]}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 80m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_CompanyId_BranchId_DocumentType",
                schema: "company_settings",
                table: "report_templates",
                columns: new[] { "CompanyId", "BranchId", "DocumentType" },
                unique: true,
                filter: "\"IsDefault\" = true AND \"IsActive\" = true AND \"BranchId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_CompanyId_DocumentType",
                schema: "company_settings",
                table: "report_templates",
                columns: new[] { "CompanyId", "DocumentType" },
                unique: true,
                filter: "\"IsDefault\" = true AND \"IsActive\" = true AND \"BranchId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_CompanyId_DocumentType_IsActive_SortOrder",
                schema: "company_settings",
                table: "report_templates",
                columns: new[] { "CompanyId", "DocumentType", "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_CompanyId_SourceSystemTemplateId",
                schema: "company_settings",
                table: "report_templates",
                columns: new[] { "CompanyId", "SourceSystemTemplateId" },
                unique: true,
                filter: "\"SourceSystemTemplateId\" IS NOT NULL AND \"IsSystem\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_report_templates_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "report_templates",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_system_report_templates_Code",
                schema: "company_settings",
                table: "system_report_templates",
                column: "Code",
                unique: true);

            migrationBuilder.EnableCompanyRls("company_settings", "report_templates");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "report_templates",
                schema: "company_settings");

            migrationBuilder.DropTable(
                name: "system_report_templates",
                schema: "company_settings");
        }
    }
}
