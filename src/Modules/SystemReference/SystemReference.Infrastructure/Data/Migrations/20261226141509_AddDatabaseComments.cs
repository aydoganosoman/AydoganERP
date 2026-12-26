using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA system IS 'Sistem genelindeki ortak referans verileri (il, ilçe, para birimi, döviz kuru, banka, vergi dairesi, birim, KDV istisna ve tevkifat kodları).';"
            );
            migrationBuilder.AlterTable(
                name: "withholding_codes",
                schema: "system",
                comment: "GİB KDV tevkifat kodu kataloğu (örn. 601, 616) ve varsayılan tevkifat oranları.");

            migrationBuilder.AlterTable(
                name: "vat_exemption_codes",
                schema: "system",
                comment: "GİB KDV istisna kodu kataloğu (e-Fatura/e-Arşiv istisna faturaları için).");

            migrationBuilder.AlterTable(
                name: "unit_codes",
                schema: "system",
                comment: "GİB/UN-ECE uyumlu ölçü birimi kodları kataloğu (örn. C62: Adet, KGM: Kilogram).");

            migrationBuilder.AlterTable(
                name: "tax_offices",
                schema: "system",
                comment: "GİB vergi dairesi kodları ve il eşleşme referans tablosu.");

            migrationBuilder.AlterTable(
                name: "exchange_rates",
                schema: "system",
                comment: "Günlük döviz kurları tablosu (varsayılan kaynak TCMB); fatura, cari ve finans çevrimlerinde kullanılır.");

            migrationBuilder.AlterTable(
                name: "districts",
                schema: "system",
                comment: "Türkiye ilçe referans listesi (illere bağlı ortak sözlük).");

            migrationBuilder.AlterTable(
                name: "currencies",
                schema: "system",
                comment: "ISO 4217 para birimi referans tablosu.");

            migrationBuilder.AlterTable(
                name: "cities",
                schema: "system",
                comment: "Türkiye il referans listesi (tüm kiracılar tarafından ortak okunur).");

            migrationBuilder.AlterTable(
                name: "banks",
                schema: "system",
                comment: "Banka, yemek kartı ve ödeme kuruluşu referans kataloğu (TBB/EFT kodları ve POS sağlayıcı bilgileriyle).");

            migrationBuilder.AlterColumn<decimal>(
                name: "RatePercent",
                schema: "system",
                table: "withholding_codes",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                comment: "Tevkifat oranı yüzde karşılığı (örn. 2/10 için 20.00, 5/10 için 50.00).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "withholding_codes",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                comment: "Tevkifat konusunun resmi açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "withholding_codes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "GİB tevkifat kodu (birincil anahtar; örn. 601, 612).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "vat_exemption_codes",
                type: "integer",
                nullable: false,
                comment: "Listeleme ekranlarındaki görüntüleme sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "vat_exemption_codes",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "İstisna kodunun resmi açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Group",
                schema: "system",
                table: "vat_exemption_codes",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                comment: "İstisna kodu grubu (örn. Tam İstisna, Kısmi İstisna, İhraç Kayıtlı).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "vat_exemption_codes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "GİB KDV istisna kodu (birincil anahtar; örn. 301, 351).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "unit_codes",
                type: "integer",
                nullable: false,
                comment: "Listeleme ekranlarındaki görüntüleme sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "unit_codes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Birim Türkçe adı (örn. Adet, Kilogram, Litre).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "unit_codes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Uluslararası/GİB birim kodu (birincil anahtar; örn. C62, KGM, LTR).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "tax_offices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Vergi dairesi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "CityPlateCode",
                schema: "system",
                table: "tax_offices",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Vergi dairesinin bulunduğu ilin plaka kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "CityName",
                schema: "system",
                table: "tax_offices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Vergi dairesinin bulunduğu il adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "tax_offices",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "GİB vergi dairesi kodu (birincil anahtar).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<int>(
                name: "Unit",
                schema: "system",
                table: "exchange_rates",
                type: "integer",
                nullable: false,
                comment: "Kurun kaç birim döviz için yayınlandığı (genellikle 1; JPY gibi bazı dövizlerde 100).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                schema: "system",
                table: "exchange_rates",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                comment: "Kur kaynağı kodu (örn. TCMB).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "RateDate",
                schema: "system",
                table: "exchange_rates",
                type: "date",
                nullable: false,
                comment: "Kurun geçerli olduğu tarih (takvim günü).",
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<decimal>(
                name: "ForexSelling",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                comment: "Döviz satış kuru (TRY karşılığı, Unit birim için).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ForexBuying",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                comment: "Döviz alış kuru (TRY karşılığı, Unit birim için).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FetchedAtUtc",
                schema: "system",
                table: "exchange_rates",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kur bilgisinin dış kaynaktan çekildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "CurrencyCode",
                schema: "system",
                table: "exchange_rates",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Döviz ISO 4217 kodu (system.currencies.Code referansı).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<decimal>(
                name: "BanknoteSelling",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                comment: "Efektif satış kuru (TRY karşılığı, Unit birim için).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "BanknoteBuying",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                comment: "Efektif alış kuru (TRY karşılığı, Unit birim için).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "system",
                table: "exchange_rates",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "districts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "İlçe adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "system",
                table: "districts",
                type: "uuid",
                nullable: false,
                comment: "Bağlı olduğu il kimliği (system.cities.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "system",
                table: "districts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Symbol",
                schema: "system",
                table: "currencies",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Para birimi sembolü (örn. ₺, $, €).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "currencies",
                type: "integer",
                nullable: false,
                comment: "Listeleme ekranlarındaki görüntüleme sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "currencies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Para birimi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "system",
                table: "currencies",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                comment: "Para biriminin seçilebilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "currencies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "ISO 4217 para birimi kodu (birincil anahtar; örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<string>(
                name: "PlateCode",
                schema: "system",
                table: "cities",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "İlin trafik plaka kodu (benzersiz; örn. 06, 34).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "cities",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "İl adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "system",
                table: "cities",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "banks",
                type: "integer",
                nullable: false,
                comment: "Listeleme ekranlarındaki görüntüleme sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "banks",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Banka, yemek kartı veya ödeme kuruluşu adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                schema: "system",
                table: "banks",
                type: "integer",
                nullable: false,
                comment: "Kuruluş türü (0: Banka / Bank, 1: Yemek Kartı / MealCard, 2: Ödeme Kuruluşu / PaymentInstitution).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "system",
                table: "banks",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                comment: "Kaydın aktif/seçilebilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true);

            migrationBuilder.AlterColumn<string>(
                name: "CardNetwork",
                schema: "system",
                table: "banks",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                comment: "Varsa kart şeması/ağı (örn. Bonus, World, Maximum, Sodexo).",
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "system",
                table: "banks",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                comment: "Varsa POS/BKM üye işyeri edinici (acquirer) kimliği.",
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "banks",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Banka veya kuruluş benzersiz kodu (birincil anahtar; örn. TBB/EFT kodu).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA system IS NULL;");
            migrationBuilder.AlterTable(
                name: "withholding_codes",
                schema: "system",
                oldComment: "GİB KDV tevkifat kodu kataloğu (örn. 601, 616) ve varsayılan tevkifat oranları.");

            migrationBuilder.AlterTable(
                name: "vat_exemption_codes",
                schema: "system",
                oldComment: "GİB KDV istisna kodu kataloğu (e-Fatura/e-Arşiv istisna faturaları için).");

            migrationBuilder.AlterTable(
                name: "unit_codes",
                schema: "system",
                oldComment: "GİB/UN-ECE uyumlu ölçü birimi kodları kataloğu (örn. C62: Adet, KGM: Kilogram).");

            migrationBuilder.AlterTable(
                name: "tax_offices",
                schema: "system",
                oldComment: "GİB vergi dairesi kodları ve il eşleşme referans tablosu.");

            migrationBuilder.AlterTable(
                name: "exchange_rates",
                schema: "system",
                oldComment: "Günlük döviz kurları tablosu (varsayılan kaynak TCMB); fatura, cari ve finans çevrimlerinde kullanılır.");

            migrationBuilder.AlterTable(
                name: "districts",
                schema: "system",
                oldComment: "Türkiye ilçe referans listesi (illere bağlı ortak sözlük).");

            migrationBuilder.AlterTable(
                name: "currencies",
                schema: "system",
                oldComment: "ISO 4217 para birimi referans tablosu.");

            migrationBuilder.AlterTable(
                name: "cities",
                schema: "system",
                oldComment: "Türkiye il referans listesi (tüm kiracılar tarafından ortak okunur).");

            migrationBuilder.AlterTable(
                name: "banks",
                schema: "system",
                oldComment: "Banka, yemek kartı ve ödeme kuruluşu referans kataloğu (TBB/EFT kodları ve POS sağlayıcı bilgileriyle).");

            migrationBuilder.AlterColumn<decimal>(
                name: "RatePercent",
                schema: "system",
                table: "withholding_codes",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldComment: "Tevkifat oranı yüzde karşılığı (örn. 2/10 için 20.00, 5/10 için 50.00).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "withholding_codes",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300,
                oldComment: "Tevkifat konusunun resmi açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "withholding_codes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "GİB tevkifat kodu (birincil anahtar; örn. 601, 612).");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "vat_exemption_codes",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Listeleme ekranlarındaki görüntüleme sırası.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "vat_exemption_codes",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "İstisna kodunun resmi açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "Group",
                schema: "system",
                table: "vat_exemption_codes",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldComment: "İstisna kodu grubu (örn. Tam İstisna, Kısmi İstisna, İhraç Kayıtlı).");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "vat_exemption_codes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "GİB KDV istisna kodu (birincil anahtar; örn. 301, 351).");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "unit_codes",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Listeleme ekranlarındaki görüntüleme sırası.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "unit_codes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Birim Türkçe adı (örn. Adet, Kilogram, Litre).");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "unit_codes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Uluslararası/GİB birim kodu (birincil anahtar; örn. C62, KGM, LTR).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "tax_offices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Vergi dairesi adı.");

            migrationBuilder.AlterColumn<string>(
                name: "CityPlateCode",
                schema: "system",
                table: "tax_offices",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Vergi dairesinin bulunduğu ilin plaka kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "CityName",
                schema: "system",
                table: "tax_offices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Vergi dairesinin bulunduğu il adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "tax_offices",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "GİB vergi dairesi kodu (birincil anahtar).");

            migrationBuilder.AlterColumn<int>(
                name: "Unit",
                schema: "system",
                table: "exchange_rates",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Kurun kaç birim döviz için yayınlandığı (genellikle 1; JPY gibi bazı dövizlerde 100).");

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                schema: "system",
                table: "exchange_rates",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldComment: "Kur kaynağı kodu (örn. TCMB).");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "RateDate",
                schema: "system",
                table: "exchange_rates",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldComment: "Kurun geçerli olduğu tarih (takvim günü).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ForexSelling",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true,
                oldComment: "Döviz satış kuru (TRY karşılığı, Unit birim için).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ForexBuying",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true,
                oldComment: "Döviz alış kuru (TRY karşılığı, Unit birim için).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FetchedAtUtc",
                schema: "system",
                table: "exchange_rates",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kur bilgisinin dış kaynaktan çekildiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "CurrencyCode",
                schema: "system",
                table: "exchange_rates",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Döviz ISO 4217 kodu (system.currencies.Code referansı).");

            migrationBuilder.AlterColumn<decimal>(
                name: "BanknoteSelling",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true,
                oldComment: "Efektif satış kuru (TRY karşılığı, Unit birim için).");

            migrationBuilder.AlterColumn<decimal>(
                name: "BanknoteBuying",
                schema: "system",
                table: "exchange_rates",
                type: "numeric(18,6)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true,
                oldComment: "Efektif alış kuru (TRY karşılığı, Unit birim için).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "system",
                table: "exchange_rates",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "districts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "İlçe adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "system",
                table: "districts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı olduğu il kimliği (system.cities.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "system",
                table: "districts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Symbol",
                schema: "system",
                table: "currencies",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Para birimi sembolü (örn. ₺, $, €).");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "currencies",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Listeleme ekranlarındaki görüntüleme sırası.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "currencies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Para birimi adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "system",
                table: "currencies",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true,
                oldComment: "Para biriminin seçilebilir olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "currencies",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "ISO 4217 para birimi kodu (birincil anahtar; örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<string>(
                name: "PlateCode",
                schema: "system",
                table: "cities",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "İlin trafik plaka kodu (benzersiz; örn. 06, 34).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "cities",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "İl adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "system",
                table: "cities",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "system",
                table: "banks",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Listeleme ekranlarındaki görüntüleme sırası.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "system",
                table: "banks",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Banka, yemek kartı veya ödeme kuruluşu adı.");

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                schema: "system",
                table: "banks",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Kuruluş türü (0: Banka / Bank, 1: Yemek Kartı / MealCard, 2: Ödeme Kuruluşu / PaymentInstitution).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "system",
                table: "banks",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true,
                oldComment: "Kaydın aktif/seçilebilir olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "CardNetwork",
                schema: "system",
                table: "banks",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true,
                oldComment: "Varsa kart şeması/ağı (örn. Bonus, World, Maximum, Sodexo).");

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "system",
                table: "banks",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true,
                oldComment: "Varsa POS/BKM üye işyeri edinici (acquirer) kimliği.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "system",
                table: "banks",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Banka veya kuruluş benzersiz kodu (birincil anahtar; örn. TBB/EFT kodu).");
        }
    }
}
