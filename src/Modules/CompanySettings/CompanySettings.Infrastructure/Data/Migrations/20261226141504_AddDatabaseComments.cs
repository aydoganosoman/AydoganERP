using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA company_settings IS 'Şirket bazlı banka hesapları, belge seri/sayaç tanımları ve varsayılan operasyonel ayarlar.';"
            );
            migrationBuilder.AlterTable(
                name: "document_series_counters",
                schema: "company_settings",
                comment: "Belge serilerinin yıl bazlı atomik sıra numarası sayaç tablosu.");

            migrationBuilder.AlterTable(
                name: "document_series",
                schema: "company_settings",
                comment: "Şirketin e-Fatura, e-Arşiv, e-İrsaliye gibi belgeler için kullandığı 3 harfli seri ön ek tanımları.");

            migrationBuilder.AlterTable(
                name: "company_defaults",
                schema: "company_settings",
                comment: "Şirket bazlı operasyonel varsayılanlar (KDV, para birimi, vade, negatif stok politikası, barkod öneki ve firma logosu).");

            migrationBuilder.AlterTable(
                name: "bank_accounts",
                schema: "company_settings",
                comment: "Şirketin fatura/tahsilat çıktılarında ve finans tanımlarında kullanılan kendi banka IBAN hesapları.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "document_series_counters",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<long>(
                name: "StartNumber",
                schema: "company_settings",
                table: "document_series_counters",
                type: "bigint",
                nullable: false,
                defaultValue: 1L,
                comment: "Serinin yıl içinde başlayacağı ilk numara (varsayılan 1).",
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: 1L);

            migrationBuilder.AlterColumn<long>(
                name: "LastNumber",
                schema: "company_settings",
                table: "document_series_counters",
                type: "bigint",
                nullable: false,
                comment: "En son tahsis edilen belge sıra numarası.",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "document_series_counters",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Year",
                schema: "company_settings",
                table: "document_series_counters",
                type: "integer",
                nullable: false,
                comment: "Sayacın ait olduğu takvim yılı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "SeriesId",
                schema: "company_settings",
                table: "document_series_counters",
                type: "uuid",
                nullable: false,
                comment: "Bağlı belge serisi kimliği (company_settings.document_series.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "company_settings",
                table: "document_series",
                type: "character(3)",
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                comment: "3 karakterlik sabit belge seri ön eki (örn. ABC, EAR).",
                oldClrType: typeof(string),
                oldType: "character(3)",
                oldFixedLength: true,
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "company_settings",
                table: "document_series",
                type: "boolean",
                nullable: false,
                comment: "İlgili belge türü için varsayılan seri olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "company_settings",
                table: "document_series",
                type: "boolean",
                nullable: false,
                comment: "Serinin yeni belge numaralamasında kullanılabilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "company_settings",
                table: "document_series",
                type: "integer",
                nullable: false,
                comment: "Belge türü (0: E-Fatura / EInvoice, 1: E-Arşiv / EArchive, 2: E-İrsaliye / EWaybill, 3: E-Müstahsil / EProducer, 4: E-Serbest Meslek / ESelfEmployment).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "company_settings",
                table: "company_defaults",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                comment: "Yeni ürün ve belgelerde varsayılan KDV oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Varsayılan ölçü birimi kodu (system.unit_codes.Code referansı; örn. C62).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "company_defaults",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<bool>(
                name: "StockFollowsDocuments",
                schema: "company_settings",
                table: "company_defaults",
                type: "boolean",
                nullable: false,
                comment: "Kesilen fatura/irsaliye/fişlerin otomatik stok hareketi oluşturup oluşturmayacağı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<int>(
                name: "SalesDueDays",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: true,
                comment: "Satış belgeleri için varsayılan ödeme vadesi (gün).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "PriceIncludesVat",
                schema: "company_settings",
                table: "company_defaults",
                type: "boolean",
                nullable: false,
                comment: "Varsayılan birim fiyat girişinin KDV dahil olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<int>(
                name: "NegativeStockPolicy",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                comment: "Negatif stok çıkış politikası (0: İzin Ver / Allow, 1: Uyar / Warn, 2: Engelle / Block).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "LogoObjectKey",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Şirket logosunun nesne depolamadaki (MinIO/S3) anahtar yolu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LogoFileName",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true,
                comment: "Yüklenen logo dosyasının orijinal adı.",
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LogoContentType",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Yüklenen logo dosyasının MIME tipi (örn. image/png).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "InvoiceScenario",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: false,
                comment: "Varsayılan e-Fatura senaryosu (1: Temel / Basic, 2: Ticari / Commercial).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Ean13Prefix",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Otomatik üretilen iç EAN-13 barkodlar için firma öneki.",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Varsayılan belge para birimi ISO 4217 kodu (örn. TRY).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "company_defaults",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "company_settings",
                table: "company_defaults",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "SwiftCode",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true,
                comment: "Döviz/uluslararası transferler için SWIFT/BIC kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "company_settings",
                table: "bank_accounts",
                type: "boolean",
                nullable: false,
                comment: "Hesabın aktif/kullanımda olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "Iban",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(34)",
                maxLength: 34,
                nullable: false,
                comment: "Uluslararası banka hesap numarası (IBAN; şirket içinde benzersiz).",
                oldClrType: typeof(string),
                oldType: "character varying(34)",
                oldMaxLength: 34);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "BranchName",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Şube adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BankName",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Banka adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "AccountNo",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Banka hesap numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AccountName",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Hesabın tanımlayıcı adı/etiketi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA company_settings IS NULL;");
            migrationBuilder.AlterTable(
                name: "document_series_counters",
                schema: "company_settings",
                oldComment: "Belge serilerinin yıl bazlı atomik sıra numarası sayaç tablosu.");

            migrationBuilder.AlterTable(
                name: "document_series",
                schema: "company_settings",
                oldComment: "Şirketin e-Fatura, e-Arşiv, e-İrsaliye gibi belgeler için kullandığı 3 harfli seri ön ek tanımları.");

            migrationBuilder.AlterTable(
                name: "company_defaults",
                schema: "company_settings",
                oldComment: "Şirket bazlı operasyonel varsayılanlar (KDV, para birimi, vade, negatif stok politikası, barkod öneki ve firma logosu).");

            migrationBuilder.AlterTable(
                name: "bank_accounts",
                schema: "company_settings",
                oldComment: "Şirketin fatura/tahsilat çıktılarında ve finans tanımlarında kullanılan kendi banka IBAN hesapları.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "document_series_counters",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<long>(
                name: "StartNumber",
                schema: "company_settings",
                table: "document_series_counters",
                type: "bigint",
                nullable: false,
                defaultValue: 1L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: 1L,
                oldComment: "Serinin yıl içinde başlayacağı ilk numara (varsayılan 1).");

            migrationBuilder.AlterColumn<long>(
                name: "LastNumber",
                schema: "company_settings",
                table: "document_series_counters",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "En son tahsis edilen belge sıra numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "document_series_counters",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Year",
                schema: "company_settings",
                table: "document_series_counters",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Sayacın ait olduğu takvim yılı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "SeriesId",
                schema: "company_settings",
                table: "document_series_counters",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı belge serisi kimliği (company_settings.document_series.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "company_settings",
                table: "document_series",
                type: "character(3)",
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character(3)",
                oldFixedLength: true,
                oldMaxLength: 3,
                oldComment: "3 karakterlik sabit belge seri ön eki (örn. ABC, EAR).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "company_settings",
                table: "document_series",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "İlgili belge türü için varsayılan seri olup olmadığı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "company_settings",
                table: "document_series",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Serinin yeni belge numaralamasında kullanılabilir olup olmadığı.");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "company_settings",
                table: "document_series",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Belge türü (0: E-Fatura / EInvoice, 1: E-Arşiv / EArchive, 2: E-İrsaliye / EWaybill, 3: E-Müstahsil / EProducer, 4: E-Serbest Meslek / ESelfEmployment).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "company_settings",
                table: "document_series",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "company_settings",
                table: "company_defaults",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldComment: "Yeni ürün ve belgelerde varsayılan KDV oranı (%).");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Varsayılan ölçü birimi kodu (system.unit_codes.Code referansı; örn. C62).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "company_defaults",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<bool>(
                name: "StockFollowsDocuments",
                schema: "company_settings",
                table: "company_defaults",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Kesilen fatura/irsaliye/fişlerin otomatik stok hareketi oluşturup oluşturmayacağı.");

            migrationBuilder.AlterColumn<int>(
                name: "SalesDueDays",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Satış belgeleri için varsayılan ödeme vadesi (gün).");

            migrationBuilder.AlterColumn<bool>(
                name: "PriceIncludesVat",
                schema: "company_settings",
                table: "company_defaults",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Varsayılan birim fiyat girişinin KDV dahil olup olmadığı.");

            migrationBuilder.AlterColumn<int>(
                name: "NegativeStockPolicy",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1,
                oldComment: "Negatif stok çıkış politikası (0: İzin Ver / Allow, 1: Uyar / Warn, 2: Engelle / Block).");

            migrationBuilder.AlterColumn<string>(
                name: "LogoObjectKey",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Şirket logosunun nesne depolamadaki (MinIO/S3) anahtar yolu.");

            migrationBuilder.AlterColumn<string>(
                name: "LogoFileName",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255,
                oldNullable: true,
                oldComment: "Yüklenen logo dosyasının orijinal adı.");

            migrationBuilder.AlterColumn<string>(
                name: "LogoContentType",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Yüklenen logo dosyasının MIME tipi (örn. image/png).");

            migrationBuilder.AlterColumn<int>(
                name: "InvoiceScenario",
                schema: "company_settings",
                table: "company_defaults",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Varsayılan e-Fatura senaryosu (1: Temel / Basic, 2: Ticari / Commercial).");

            migrationBuilder.AlterColumn<string>(
                name: "Ean13Prefix",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Otomatik üretilen iç EAN-13 barkodlar için firma öneki.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "company_settings",
                table: "company_defaults",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Varsayılan belge para birimi ISO 4217 kodu (örn. TRY).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "company_defaults",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "company_settings",
                table: "company_defaults",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "SwiftCode",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldNullable: true,
                oldComment: "Döviz/uluslararası transferler için SWIFT/BIC kodu.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "company_settings",
                table: "bank_accounts",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Hesabın aktif/kullanımda olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Iban",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(34)",
                maxLength: 34,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(34)",
                oldMaxLength: 34,
                oldComment: "Uluslararası banka hesap numarası (IBAN; şirket içinde benzersiz).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "BranchName",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Şube adı.");

            migrationBuilder.AlterColumn<string>(
                name: "BankName",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Banka adı.");

            migrationBuilder.AlterColumn<string>(
                name: "AccountNo",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Banka hesap numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "AccountName",
                schema: "company_settings",
                table: "bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Hesabın tanımlayıcı adı/etiketi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "company_settings",
                table: "bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
