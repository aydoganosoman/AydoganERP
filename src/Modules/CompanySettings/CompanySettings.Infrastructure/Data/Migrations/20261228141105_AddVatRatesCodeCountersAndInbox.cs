using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVatRatesCodeCountersAndInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "code_counters",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    CounterType = table.Column<int>(type: "integer", nullable: false, comment: "Sayaç türü (0: Stok/Ürün / Product, 1: Cari / Customer)."),
                    Prefix = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Kod ön eki (örn. STK-, CRI-)."),
                    DigitLength = table.Column<int>(type: "integer", nullable: false, comment: "Sayısal bölümün sıfır dolgulu hane uzunluğu (1..12)."),
                    LastNumber = table.Column<long>(type: "bigint", nullable: false, comment: "Son kullanılan veya başlangıç öncesi son sıra numarası."),
                    AutoGenerate = table.Column<bool>(type: "boolean", nullable: false, comment: "Yeni kayıtlarda kod boş bırakıldığında otomatik üretilip üretilmeyeceği.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_code_counters", x => x.Id);
                },
                comment: "Stok (SKU) ve cari kart kodları için şirket bazlı atomik sıra numarası sayaç ayarları.");

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "company_settings",
                columns: table => new
                {
                    MessageId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Tüketilen entegrasyon mesajının benzersiz kimliği (UUID)."),
                    Consumer = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false, comment: "Mesajı işleyen RabbitMQ tüketici sınıfının tam adı."),
                    ProcessedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Mesajın başarıyla işlendiği zaman (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inbox_messages", x => new { x.MessageId, x.Consumer });
                },
                comment: "Idempotent Inbox tablosu; tüketilen RabbitMQ entegrasyon mesajlarının aynı tüketici tarafından tekrar işlenmesini engeller.");

            migrationBuilder.CreateTable(
                name: "vat_rates",
                schema: "company_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Şirket içinde benzersiz KDV tanım kodu (örn. KDV0, KDV1, KDV10, KDV20)."),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "KDV oranı görünen adı (örn. %20 KDV)."),
                    Rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, comment: "KDV yüzdesi (0..100)."),
                    OkcDepartmentNo = table.Column<int>(type: "integer", nullable: true, comment: "Opsiyonel ÖKC/yazarkasa departman numarası (1..99)."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "Yeni kart ve satırlarda varsayılan KDV oranı olup olmadığı."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "KDV oranının aktif/seçilebilir olup olmadığı."),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, comment: "Listeleme sıralama numarası.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vat_rates", x => x.Id);
                },
                comment: "Şirket bazında yönetilebilir KDV oranları tablosu (yeni şirkette %0, %1, %10, %20 otomatik tanımlanır).");

            migrationBuilder.CreateIndex(
                name: "IX_code_counters_TenantId_CompanyId_CounterType",
                schema: "company_settings",
                table: "code_counters",
                columns: new[] { "TenantId", "CompanyId", "CounterType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_code_counters_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "code_counters",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_inbox_messages_ProcessedOn",
                schema: "company_settings",
                table: "inbox_messages",
                column: "ProcessedOn");

            migrationBuilder.CreateIndex(
                name: "IX_vat_rates_TenantId_CompanyId",
                schema: "company_settings",
                table: "vat_rates",
                columns: new[] { "TenantId", "CompanyId" },
                unique: true,
                filter: "\"IsDefault\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_vat_rates_TenantId_CompanyId_Code",
                schema: "company_settings",
                table: "vat_rates",
                columns: new[] { "TenantId", "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vat_rates_TenantId_CompanyId_Id",
                schema: "company_settings",
                table: "vat_rates",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("company_settings", "vat_rates");
            migrationBuilder.EnableCompanyRls("company_settings", "code_counters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "code_counters",
                schema: "company_settings");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "company_settings");

            migrationBuilder.DropTable(
                name: "vat_rates",
                schema: "company_settings");
        }
    }
}
