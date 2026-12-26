using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA master IS 'Kiracı (tenant), şirket, abonelik/lisans, kullanıcı, rol, yetki ve genel mesajlaşma (outbox/inbox) tabloları.';"
            );
            migrationBuilder.AlterTable(
                name: "tenants",
                schema: "master",
                comment: "Platformdaki kiracı (abone müşteri/organizasyon) tanımları, abonelik planı, kota üst sınırları ve lisans yaşam döngüsü bilgileri.");

            migrationBuilder.AlterTable(
                name: "tenant_license_events",
                schema: "master",
                comment: "Kiracı lisans, plan, kota ve durum değişikliklerinin denetim (audit) geçmişi.");

            migrationBuilder.AlterTable(
                name: "tenant_features",
                schema: "master",
                comment: "Kiracı bazlı modül/özellik açma-kapama (feature flag) ayarları; plan varsayılanlarını ezmek için kullanılır.");

            migrationBuilder.AlterTable(
                name: "tenant_billing_records",
                schema: "master",
                comment: "Platformun kiracıya kestiği abonelik dönem faturaları ve tahsilat/ödeme kayıtları.");

            migrationBuilder.AlterTable(
                name: "tenant_billing_profiles",
                schema: "master",
                comment: "Kiracının abonelik faturalandırması için kullanılan resmi unvan, vergi, e-fatura ve iletişim profili (1-1 tenants ilişkisi).");

            migrationBuilder.AlterTable(
                name: "outbox_messages",
                schema: "master",
                comment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.AlterTable(
                name: "inbox_messages",
                schema: "master",
                comment: "Idempotent Inbox tablosu; tüketilen RabbitMQ entegrasyon mesajlarının aynı tüketici tarafından tekrar işlenmesini engeller.");

            migrationBuilder.AlterTable(
                name: "company_einvoice_settings",
                schema: "master",
                comment: "Şirket bazlı e-Fatura / e-Arşiv / e-İrsaliye özel entegratör bağlantı ve şifreli kimlik bilgileri.");

            migrationBuilder.AlterTable(
                name: "companies",
                schema: "master",
                comment: "Bir kiracıya bağlı yasal şirket/firma kartları; ERP içindeki operasyonel veriler TenantId + CompanyId ile şirket bazında izole edilir.");

            migrationBuilder.AlterColumn<int>(
                name: "UserLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                comment: "Plan varsayılanını ezen özel maksimum kullanıcı sayısı; NULL ise plan limiti geçerlidir.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "TrialEndsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Deneme süresinin bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SuspensionReason",
                schema: "master",
                table: "tenants",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Kiracı askıya alındıysa yönetici tarafından girilen gerekçe.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Subdomain",
                schema: "master",
                table: "tenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Kiracıya özel alt alan adı (benzersiz; örn. firma.aydogerp.com).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<int>(
                name: "StorageQuotaMbOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                comment: "Plan varsayılanını ezen depolama kotası (MB); NULL ise plan limiti geçerlidir.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Plan",
                schema: "master",
                table: "tenants",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Basic",
                comment: "Abonelik plan kodu (örn. Basic, Pro, Enterprise).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldDefaultValue: "Basic");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "master",
                table: "tenants",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Kiracı organizasyonun görünen adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<int>(
                name: "MonthlyEInvoiceLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                comment: "Plan varsayılanını ezen aylık e-belge kotası; NULL ise plan limiti geçerlidir.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "LicenseStatus",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                comment: "Lisans durumu (0: Deneme / Trial, 1: Aktif / Active, 2: Ek Süre / GracePeriod, 3: Süresi Doldu / Expired, 4: Askıda / Suspended).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LicenseStartsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Aktif lisans döneminin başlangıç zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LicenseEndsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Aktif lisans döneminin bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "master",
                table: "tenants",
                type: "boolean",
                nullable: false,
                comment: "Kiracının sistem genelinde aktif olup olmadığı (false ise erişim kapalı).",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<int>(
                name: "GracePeriodDays",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 7,
                comment: "Lisans bitişinden sonra tanınan ek kullanım süresi (gün).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 7);

            migrationBuilder.AlterColumn<string>(
                name: "CustomDomain",
                schema: "master",
                table: "tenants",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Varsa kiracının tanımladığı özel alan adı (benzersiz).",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<int>(
                name: "CompanyLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                comment: "Plan varsayılanını ezen maksimum şirket sayısı; NULL ise plan limiti geçerlidir.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "tenants",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_license_events",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Summary",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                comment: "Olayın kısa okunabilir özeti.",
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<Guid>(
                name: "PerformedByUserId",
                schema: "master",
                table: "tenant_license_events",
                type: "uuid",
                nullable: true,
                comment: "İşlemi yapan kullanıcı kimliği (master.users.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "OldValue",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Değişiklik öncesi değer.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "İşlemle ilgili ek açıklama veya gerekçe.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NewValue",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Değişiklik sonrası değer.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                comment: "Olay tipi kodu (örn. PlanChanged, LicenseExtended, Suspended).",
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "tenant_license_events",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "tenant_license_events",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "UpdatedBy",
                schema: "master",
                table: "tenant_features",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Ayarı son güncelleyen yönetici e-posta/kimlik bilgisi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "tenant_features",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<bool>(
                name: "IsEnabled",
                schema: "master",
                table: "tenant_features",
                type: "boolean",
                nullable: false,
                comment: "Özelliğin bu kiracı için açık (true) veya kapalı (false) olduğu bilgisi.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "FeatureKey",
                schema: "master",
                table: "tenant_features",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Özellik veya modül anahtarı (örn. module.finance, module.inventory.serial_tracking).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_features",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "master",
                table: "tenant_billing_records",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                comment: "Uygulanan KDV oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "TotalAmount",
                schema: "master",
                table: "tenant_billing_records",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "KDV dahil toplam abonelik tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_billing_records",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PeriodStart",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Faturalanan abonelik döneminin başlangıç tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PeriodEnd",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Faturalanan abonelik döneminin bitiş tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<int>(
                name: "PaymentStatus",
                schema: "master",
                table: "tenant_billing_records",
                type: "integer",
                nullable: false,
                comment: "Ödeme durumu (0: Bekliyor / Pending, 1: Ödendi / Paid, 2: Gecikmiş / Overdue, 3: Feragat Edildi / Waived).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "PaymentMethod",
                schema: "master",
                table: "tenant_billing_records",
                type: "integer",
                nullable: false,
                comment: "Ödeme yöntemi (0: Havale/EFT / BankTransfer, 1: Kredi Kartı / CreditCard, 2: Nakit / Cash, 3: Ücretsiz-Demo / CompOrDemo).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PaidAt",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Ödemenin tahsil edildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Fatura veya ödeme ile ilgili ek notlar.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceNumber",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Kesilen abonelik faturasının numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Ettn",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "E-Fatura/E-Arşiv evrensel tekil tanımlama numarası (ETTN).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                schema: "master",
                table: "tenant_billing_records",
                type: "uuid",
                nullable: true,
                comment: "Kaydı oluşturan kullanıcı kimliği (master.users.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "master",
                table: "tenant_billing_records",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "KDV hariç abonelik tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "tenant_billing_records",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()");

            migrationBuilder.AlterColumn<string>(
                name: "TradeRegisterNo",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Ticaret sicil numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TaxOffice",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Bağlı bulunulan vergi dairesi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Vergi kimlik numarası (VKN) veya T.C. kimlik numarası (TCKN).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Fatura adresi posta kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Faturalandırma iletişim telefon numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MersisNo",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "MERSİS numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LegalTitle",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "Fatura kesilecek resmi ticari unvan veya ad-soyad.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<bool>(
                name: "IsEInvoiceTaxpayer",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "boolean",
                nullable: false,
                comment: "Kiracının GİB e-Fatura mükellefi olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "EInvoiceAlias",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                comment: "E-Fatura posta kutusu (PK) etiketi.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "uuid",
                nullable: true,
                comment: "İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CustomerType",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "integer",
                nullable: false,
                comment: "Müşteri tipi (0: Kurumsal / Corporate, 1: Bireysel / Individual).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Country",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Türkiye",
                comment: "Fatura adresi ülkesi.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldDefaultValue: "Türkiye");

            migrationBuilder.AlterColumn<string>(
                name: "ContractNo",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Varsa abonelik sözleşme numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactName",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Faturalandırma iletişim kişisi adı soyadı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "uuid",
                nullable: true,
                comment: "İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BillingEmail",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Abonelik faturalarının gönderileceği e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "BillingCycle",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "integer",
                nullable: false,
                comment: "Faturalama dönemi (0: Aylık / Monthly, 1: Yıllık / Yearly, 2: Özel / Custom).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "BillingCurrency",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Faturalama para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<string>(
                name: "AdminNotes",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Platform yöneticilerinin tuttuğu iç notlar.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Açık fatura adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "uuid",
                nullable: false,
                comment: "Bağlı kiracı kimliği (master.tenants.Id; birincil anahtar).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                schema: "master",
                table: "outbox_messages",
                type: "integer",
                nullable: false,
                comment: "Başarısız yayınlama deneme sayısı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                schema: "master",
                table: "outbox_messages",
                type: "jsonb",
                nullable: false,
                comment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OccurredOn",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockedUntil",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FailedOn",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "master",
                table: "outbox_messages",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Entegrasyon olayının tam .NET tip adı (AssemblyQualifiedName).",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Error",
                schema: "master",
                table: "outbox_messages",
                type: "text",
                nullable: true,
                comment: "Son başarısız denemenin hata mesajı veya istisna detayı.",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "outbox_messages",
                type: "uuid",
                nullable: false,
                comment: "Outbox mesajının benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "master",
                table: "inbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Mesajın başarıyla işlendiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Consumer",
                schema: "master",
                table: "inbox_messages",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "Mesajı işleyen RabbitMQ tüketici sınıfının tam adı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<Guid>(
                name: "MessageId",
                schema: "master",
                table: "inbox_messages",
                type: "uuid",
                nullable: false,
                comment: "Tüketilen entegrasyon mesajının benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Username",
                schema: "master",
                table: "company_einvoice_settings",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Entegratör servis kullanıcı adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<Guid>(
                name: "UpdatedByUserId",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                comment: "Ayarı son güncelleyen kullanıcı kimliği (master.users.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "company_einvoice_settings",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Provider",
                schema: "master",
                table: "company_einvoice_settings",
                type: "integer",
                nullable: false,
                comment: "E-Belge özel entegratörü (1: MySoft, 2: Bien, 3: AydoganGateway).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<bool>(
                name: "IsTestMode",
                schema: "master",
                table: "company_einvoice_settings",
                type: "boolean",
                nullable: false,
                comment: "Test/sandbox ortamına bağlanılıp bağlanılmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "master",
                table: "company_einvoice_settings",
                type: "boolean",
                nullable: false,
                comment: "E-Belge entegrasyon ayarının aktif olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "EncryptedPassword",
                schema: "master",
                table: "company_einvoice_settings",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                comment: "Uygulama şifrelemesi ile saklanan entegratör servis parolası/API anahtarı.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000);

            migrationBuilder.AlterColumn<string>(
                name: "ConnectorGuid",
                schema: "master",
                table: "company_einvoice_settings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Varsa entegratör konnektör veya şube GUID tanımlayıcısı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Website",
                schema: "master",
                table: "companies",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Şirket web sitesi adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TradeRegisterTitle",
                schema: "master",
                table: "companies",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Ticaret sicil gazetesindeki resmi unvan.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TradeRegisterNo",
                schema: "master",
                table: "companies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Ticaret sicil numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "TaxOffice",
                schema: "master",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Şirketin bağlı olduğu vergi dairesi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                schema: "master",
                table: "companies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Vergi kimlik numarası (VKN) veya şahıs firmasında TCKN.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TapdkNo",
                schema: "master",
                table: "companies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Varsa TAPDK belge numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "master",
                table: "companies",
                type: "integer",
                nullable: false,
                comment: "Şirket durumu (0: Aktif / Active, 1: Askıda / Suspended).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "ShortName",
                schema: "master",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Arayüzde kullanılan kısa firma adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "master",
                table: "companies",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Şirket telefon numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "master",
                table: "companies",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "Şirketin resmi tam unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<string>(
                name: "MersisNo",
                schema: "master",
                table: "companies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "MERSİS numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "master",
                table: "companies",
                type: "boolean",
                nullable: false,
                comment: "Kiracının varsayılan şirketi olup olmadığı (kiracı başına en fazla 1 adet true).",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "HeadquartersAddress",
                schema: "master",
                table: "companies",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Şirket merkez adresi (ticaret sicil adresi).",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Fax",
                schema: "master",
                table: "companies",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Şirket faks numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "EstablishmentDate",
                schema: "master",
                table: "companies",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Şirket kuruluş tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "master",
                table: "companies",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Şirket iletişim e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: true,
                comment: "İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "master",
                table: "companies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Şirketin ana muhasebe para birimi ISO 4217 kodu (örn. TRY).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<int>(
                name: "CompanyType",
                schema: "master",
                table: "companies",
                type: "integer",
                nullable: false,
                comment: "Şirket tipi (0: Tüzel/Kurumsal / Corporate, 1: Şahıs/Bireysel / Individual).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: true,
                comment: "İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Capital",
                schema: "master",
                table: "companies",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Şirketin ödenmiş/kayıtlı sermaye tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "master",
                table: "companies",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Yazışma / açık adres satırı.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA master IS NULL;");
            migrationBuilder.AlterTable(
                name: "tenants",
                schema: "master",
                oldComment: "Platformdaki kiracı (abone müşteri/organizasyon) tanımları, abonelik planı, kota üst sınırları ve lisans yaşam döngüsü bilgileri.");

            migrationBuilder.AlterTable(
                name: "tenant_license_events",
                schema: "master",
                oldComment: "Kiracı lisans, plan, kota ve durum değişikliklerinin denetim (audit) geçmişi.");

            migrationBuilder.AlterTable(
                name: "tenant_features",
                schema: "master",
                oldComment: "Kiracı bazlı modül/özellik açma-kapama (feature flag) ayarları; plan varsayılanlarını ezmek için kullanılır.");

            migrationBuilder.AlterTable(
                name: "tenant_billing_records",
                schema: "master",
                oldComment: "Platformun kiracıya kestiği abonelik dönem faturaları ve tahsilat/ödeme kayıtları.");

            migrationBuilder.AlterTable(
                name: "tenant_billing_profiles",
                schema: "master",
                oldComment: "Kiracının abonelik faturalandırması için kullanılan resmi unvan, vergi, e-fatura ve iletişim profili (1-1 tenants ilişkisi).");

            migrationBuilder.AlterTable(
                name: "outbox_messages",
                schema: "master",
                oldComment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.AlterTable(
                name: "inbox_messages",
                schema: "master",
                oldComment: "Idempotent Inbox tablosu; tüketilen RabbitMQ entegrasyon mesajlarının aynı tüketici tarafından tekrar işlenmesini engeller.");

            migrationBuilder.AlterTable(
                name: "company_einvoice_settings",
                schema: "master",
                oldComment: "Şirket bazlı e-Fatura / e-Arşiv / e-İrsaliye özel entegratör bağlantı ve şifreli kimlik bilgileri.");

            migrationBuilder.AlterTable(
                name: "companies",
                schema: "master",
                oldComment: "Bir kiracıya bağlı yasal şirket/firma kartları; ERP içindeki operasyonel veriler TenantId + CompanyId ile şirket bazında izole edilir.");

            migrationBuilder.AlterColumn<int>(
                name: "UserLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Plan varsayılanını ezen özel maksimum kullanıcı sayısı; NULL ise plan limiti geçerlidir.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "TrialEndsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Deneme süresinin bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "SuspensionReason",
                schema: "master",
                table: "tenants",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Kiracı askıya alındıysa yönetici tarafından girilen gerekçe.");

            migrationBuilder.AlterColumn<string>(
                name: "Subdomain",
                schema: "master",
                table: "tenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Kiracıya özel alt alan adı (benzersiz; örn. firma.aydogerp.com).");

            migrationBuilder.AlterColumn<int>(
                name: "StorageQuotaMbOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Plan varsayılanını ezen depolama kotası (MB); NULL ise plan limiti geçerlidir.");

            migrationBuilder.AlterColumn<string>(
                name: "Plan",
                schema: "master",
                table: "tenants",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Basic",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldDefaultValue: "Basic",
                oldComment: "Abonelik plan kodu (örn. Basic, Pro, Enterprise).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "master",
                table: "tenants",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Kiracı organizasyonun görünen adı.");

            migrationBuilder.AlterColumn<int>(
                name: "MonthlyEInvoiceLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Plan varsayılanını ezen aylık e-belge kotası; NULL ise plan limiti geçerlidir.");

            migrationBuilder.AlterColumn<int>(
                name: "LicenseStatus",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 1,
                oldComment: "Lisans durumu (0: Deneme / Trial, 1: Aktif / Active, 2: Ek Süre / GracePeriod, 3: Süresi Doldu / Expired, 4: Askıda / Suspended).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LicenseStartsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Aktif lisans döneminin başlangıç zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LicenseEndsAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Aktif lisans döneminin bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "master",
                table: "tenants",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Kiracının sistem genelinde aktif olup olmadığı (false ise erişim kapalı).");

            migrationBuilder.AlterColumn<int>(
                name: "GracePeriodDays",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 7,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 7,
                oldComment: "Lisans bitişinden sonra tanınan ek kullanım süresi (gün).");

            migrationBuilder.AlterColumn<string>(
                name: "CustomDomain",
                schema: "master",
                table: "tenants",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Varsa kiracının tanımladığı özel alan adı (benzersiz).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<int>(
                name: "CompanyLimitOverride",
                schema: "master",
                table: "tenants",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Plan varsayılanını ezen maksimum şirket sayısı; NULL ise plan limiti geçerlidir.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "tenants",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_license_events",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Summary",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300,
                oldComment: "Olayın kısa okunabilir özeti.");

            migrationBuilder.AlterColumn<Guid>(
                name: "PerformedByUserId",
                schema: "master",
                table: "tenant_license_events",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İşlemi yapan kullanıcı kimliği (master.users.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "OldValue",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Değişiklik öncesi değer.");

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "İşlemle ilgili ek açıklama veya gerekçe.");

            migrationBuilder.AlterColumn<string>(
                name: "NewValue",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Değişiklik sonrası değer.");

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "master",
                table: "tenant_license_events",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldComment: "Olay tipi kodu (örn. PlanChanged, LicenseExtended, Suspended).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "tenant_license_events",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "tenant_license_events",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "UpdatedBy",
                schema: "master",
                table: "tenant_features",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Ayarı son güncelleyen yönetici e-posta/kimlik bilgisi.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "tenant_features",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsEnabled",
                schema: "master",
                table: "tenant_features",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Özelliğin bu kiracı için açık (true) veya kapalı (false) olduğu bilgisi.");

            migrationBuilder.AlterColumn<string>(
                name: "FeatureKey",
                schema: "master",
                table: "tenant_features",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Özellik veya modül anahtarı (örn. module.finance, module.inventory.serial_tracking).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_features",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "master",
                table: "tenant_billing_records",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldComment: "Uygulanan KDV oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "TotalAmount",
                schema: "master",
                table: "tenant_billing_records",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "KDV dahil toplam abonelik tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_billing_records",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PeriodStart",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Faturalanan abonelik döneminin başlangıç tarihi (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PeriodEnd",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Faturalanan abonelik döneminin bitiş tarihi (UTC).");

            migrationBuilder.AlterColumn<int>(
                name: "PaymentStatus",
                schema: "master",
                table: "tenant_billing_records",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Ödeme durumu (0: Bekliyor / Pending, 1: Ödendi / Paid, 2: Gecikmiş / Overdue, 3: Feragat Edildi / Waived).");

            migrationBuilder.AlterColumn<int>(
                name: "PaymentMethod",
                schema: "master",
                table: "tenant_billing_records",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Ödeme yöntemi (0: Havale/EFT / BankTransfer, 1: Kredi Kartı / CreditCard, 2: Nakit / Cash, 3: Ücretsiz-Demo / CompOrDemo).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PaidAt",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Ödemenin tahsil edildiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Fatura veya ödeme ile ilgili ek notlar.");

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceNumber",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Kesilen abonelik faturasının numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Ettn",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "E-Fatura/E-Arşiv evrensel tekil tanımlama numarası (ETTN).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "master",
                table: "tenant_billing_records",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                schema: "master",
                table: "tenant_billing_records",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kaydı oluşturan kullanıcı kimliği (master.users.Id referansı).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "tenant_billing_records",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "master",
                table: "tenant_billing_records",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "KDV hariç abonelik tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "tenant_billing_records",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "now()",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "TradeRegisterNo",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Ticaret sicil numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "TaxOffice",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Bağlı bulunulan vergi dairesi adı.");

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Vergi kimlik numarası (VKN) veya T.C. kimlik numarası (TCKN).");

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Fatura adresi posta kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Faturalandırma iletişim telefon numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "MersisNo",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "MERSİS numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "LegalTitle",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "Fatura kesilecek resmi ticari unvan veya ad-soyad.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsEInvoiceTaxpayer",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Kiracının GİB e-Fatura mükellefi olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "EInvoiceAlias",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true,
                oldComment: "E-Fatura posta kutusu (PK) etiketi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).");

            migrationBuilder.AlterColumn<int>(
                name: "CustomerType",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Müşteri tipi (0: Kurumsal / Corporate, 1: Bireysel / Individual).");

            migrationBuilder.AlterColumn<string>(
                name: "Country",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Türkiye",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldDefaultValue: "Türkiye",
                oldComment: "Fatura adresi ülkesi.");

            migrationBuilder.AlterColumn<string>(
                name: "ContractNo",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Varsa abonelik sözleşme numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "ContactName",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Faturalandırma iletişim kişisi adı soyadı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "BillingEmail",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Abonelik faturalarının gönderileceği e-posta adresi.");

            migrationBuilder.AlterColumn<int>(
                name: "BillingCycle",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Faturalama dönemi (0: Aylık / Monthly, 1: Yıllık / Yearly, 2: Özel / Custom).");

            migrationBuilder.AlterColumn<string>(
                name: "BillingCurrency",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Faturalama para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<string>(
                name: "AdminNotes",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Platform yöneticilerinin tuttuğu iç notlar.");

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Açık fatura adresi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_billing_profiles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı kiracı kimliği (master.tenants.Id; birincil anahtar).");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                schema: "master",
                table: "outbox_messages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Başarısız yayınlama deneme sayısı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.");

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                schema: "master",
                table: "outbox_messages",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OccurredOn",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockedUntil",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FailedOn",
                schema: "master",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "master",
                table: "outbox_messages",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Entegrasyon olayının tam .NET tip adı (AssemblyQualifiedName).");

            migrationBuilder.AlterColumn<string>(
                name: "Error",
                schema: "master",
                table: "outbox_messages",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComment: "Son başarısız denemenin hata mesajı veya istisna detayı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "outbox_messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Outbox mesajının benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "master",
                table: "inbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Mesajın başarıyla işlendiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Consumer",
                schema: "master",
                table: "inbox_messages",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "Mesajı işleyen RabbitMQ tüketici sınıfının tam adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "MessageId",
                schema: "master",
                table: "inbox_messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Tüketilen entegrasyon mesajının benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Username",
                schema: "master",
                table: "company_einvoice_settings",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Entegratör servis kullanıcı adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "UpdatedByUserId",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ayarı son güncelleyen kullanıcı kimliği (master.users.Id referansı).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "company_einvoice_settings",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Provider",
                schema: "master",
                table: "company_einvoice_settings",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "E-Belge özel entegratörü (1: MySoft, 2: Bien, 3: AydoganGateway).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsTestMode",
                schema: "master",
                table: "company_einvoice_settings",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Test/sandbox ortamına bağlanılıp bağlanılmadığı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "master",
                table: "company_einvoice_settings",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "E-Belge entegrasyon ayarının aktif olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "EncryptedPassword",
                schema: "master",
                table: "company_einvoice_settings",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldComment: "Uygulama şifrelemesi ile saklanan entegratör servis parolası/API anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "ConnectorGuid",
                schema: "master",
                table: "company_einvoice_settings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Varsa entegratör konnektör veya şube GUID tanımlayıcısı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "company_einvoice_settings",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Website",
                schema: "master",
                table: "companies",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Şirket web sitesi adresi.");

            migrationBuilder.AlterColumn<string>(
                name: "TradeRegisterTitle",
                schema: "master",
                table: "companies",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Ticaret sicil gazetesindeki resmi unvan.");

            migrationBuilder.AlterColumn<string>(
                name: "TradeRegisterNo",
                schema: "master",
                table: "companies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Ticaret sicil numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "TaxOffice",
                schema: "master",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Şirketin bağlı olduğu vergi dairesi adı.");

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                schema: "master",
                table: "companies",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Vergi kimlik numarası (VKN) veya şahıs firmasında TCKN.");

            migrationBuilder.AlterColumn<string>(
                name: "TapdkNo",
                schema: "master",
                table: "companies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Varsa TAPDK belge numarası.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "master",
                table: "companies",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Şirket durumu (0: Aktif / Active, 1: Askıda / Suspended).");

            migrationBuilder.AlterColumn<string>(
                name: "ShortName",
                schema: "master",
                table: "companies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Arayüzde kullanılan kısa firma adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "master",
                table: "companies",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Şirket telefon numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "master",
                table: "companies",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "Şirketin resmi tam unvanı.");

            migrationBuilder.AlterColumn<string>(
                name: "MersisNo",
                schema: "master",
                table: "companies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "MERSİS numarası.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "master",
                table: "companies",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Kiracının varsayılan şirketi olup olmadığı (kiracı başına en fazla 1 adet true).");

            migrationBuilder.AlterColumn<string>(
                name: "HeadquartersAddress",
                schema: "master",
                table: "companies",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Şirket merkez adresi (ticaret sicil adresi).");

            migrationBuilder.AlterColumn<string>(
                name: "Fax",
                schema: "master",
                table: "companies",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Şirket faks numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EstablishmentDate",
                schema: "master",
                table: "companies",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Şirket kuruluş tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "master",
                table: "companies",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Şirket iletişim e-posta adresi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "master",
                table: "companies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Şirketin ana muhasebe para birimi ISO 4217 kodu (örn. TRY).");

            migrationBuilder.AlterColumn<int>(
                name: "CompanyType",
                schema: "master",
                table: "companies",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Şirket tipi (0: Tüzel/Kurumsal / Corporate, 1: Şahıs/Bireysel / Individual).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Capital",
                schema: "master",
                table: "companies",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Şirketin ödenmiş/kayıtlı sermaye tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "master",
                table: "companies",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Yazışma / açık adres satırı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "companies",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
