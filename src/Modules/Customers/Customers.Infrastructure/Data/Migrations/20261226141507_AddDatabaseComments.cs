using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Customers.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA customers IS 'Cari hesap (müşteri/tedarikçi) kartları, şubeler, yetkililer, banka hesapları, e-belge etiketleri, belgeler ve notlar.';"
            );
            migrationBuilder.AlterTable(
                name: "customers",
                schema: "customers",
                comment: "Cari hesap (müşteri / tedarikçi) ana kartları; vergi, iletişim, merkez adres ve sınıflandırma bilgilerini içerir.");

            migrationBuilder.AlterTable(
                name: "customer_numbers",
                schema: "customers",
                comment: "Cariye ait sektörel veya özel sicil/abone numaraları (TAPDK, MERSİS, EPDK vb.).");

            migrationBuilder.AlterTable(
                name: "customer_notes",
                schema: "customers",
                comment: "Cari kartına eklenen tarihçeli kullanıcı notları.");

            migrationBuilder.AlterTable(
                name: "customer_einvoice_aliases",
                schema: "customers",
                comment: "Carinin GİB e-Fatura ve e-İrsaliye posta kutusu (PK) etiket tanımları.");

            migrationBuilder.AlterTable(
                name: "customer_documents",
                schema: "customers",
                comment: "Cariye eklenen sözleşme, fiyat listesi, vergi levhası, imza sirküleri vb. dosya üst verileri (dosya içeriği MinIO/S3'te saklanır).");

            migrationBuilder.AlterTable(
                name: "customer_contacts",
                schema: "customers",
                comment: "Cari bünyesindeki yetkili/ilgili kişi kayıtları.");

            migrationBuilder.AlterTable(
                name: "customer_branches",
                schema: "customers",
                comment: "Cariye ait şube veya teslimat adresleri (irsaliye ve sevkiyat seçimi için).");

            migrationBuilder.AlterTable(
                name: "customer_bank_accounts",
                schema: "customers",
                comment: "Cari hesaba ait banka ve IBAN bilgileri (tedarikçi ödemeleri ve mutabakat için).");

            migrationBuilder.AlterColumn<string>(
                name: "Website",
                schema: "customers",
                table: "customers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Web sitesi adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                comment: "Cari tipi (0: Müşteri / Customer, 1: Tedarikçi / Supplier, 2: Müşteri ve Tedarikçi / Both).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "TaxOfficeCode",
                schema: "customers",
                table: "customers",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "GİB vergi dairesi kodu (system.tax_offices.Code referansı).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TaxOffice",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Vergi dairesi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Vergi kimlik numarası (VKN - 10 hane) veya T.C. kimlik numarası (TCKN - 11 hane).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SurName",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Şahıs carilerde soyad.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Street",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Cadde / sokak adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                comment: "Cari durum (0: Aktif / Active, 1: Pasif / Passive, 2: Blokeli / Blocked).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "SalesDueDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: true,
                comment: "Bu cariye kesilen satış faturaları için varsayılan vade (gün).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PurchaseDueDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: true,
                comment: "Bu cariden alınan alış faturaları için varsayılan vade (gün).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "customers",
                table: "customers",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true,
                comment: "5 haneli posta kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(5)",
                oldMaxLength: 5,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "customers",
                table: "customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Telefon numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PartyType",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                comment: "Kişilik türü (1: Gerçek Kişi / Individual, 2: Tüzel Kişi / Entity).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Neighborhood",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Mahalle adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Şahıs carilerde ad.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Fax",
                schema: "customers",
                table: "customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Faks numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "İletişim e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DoorNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Daire / iç kapı numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                comment: "İlçe kimliği (system.districts.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "customers",
                table: "customers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "Carinin tam ticari unvanı veya görünen adı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "customers",
                table: "customers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Şirket içinde benzersiz cari hesap kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                comment: "İl kimliği (system.cities.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId3",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                comment: "3. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId2",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                comment: "2. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId1",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                comment: "1. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BuildingNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Bina / dış kapı numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "customers",
                table: "customers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Açık adres satırı.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "NumberType",
                schema: "customers",
                table: "customer_numbers",
                type: "integer",
                nullable: false,
                comment: "Numara türü (1: TAPDK, 2: MERSİS, 3: EPDK, 4: Müşteri No / CustomerNo).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "customers",
                table: "customer_numbers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "İlgili numara değeri veya açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "customers",
                table: "customer_notes",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                comment: "Not metni.",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<DateTime>(
                name: "Date",
                schema: "customers",
                table: "customer_notes",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Notun ilgili olduğu işlem/hatırlatma tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "customers",
                table: "customer_notes",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                comment: "Kaydı oluşturan kullanıcı kimliği veya e-posta bilgisi.",
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "customers",
                table: "customer_notes",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "boolean",
                nullable: false,
                comment: "Bu belge türü için varsayılan etiket olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentKind",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "integer",
                nullable: false,
                comment: "Belge türü (1: E-Fatura / EInvoice, 2: E-İrsaliye / EDespatch).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Alias",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "GİB posta kutusu (PK) veya gönderici birim etiketi (örn. urn:mail:defaultpk@...).",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ValidUntil",
                schema: "customers",
                table: "customer_documents",
                type: "date",
                nullable: true,
                comment: "Varsa belgenin geçerlilik bitiş tarihi (örn. sözleşme/yetki belgesi).",
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                comment: "Belge başlığı.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<long>(
                name: "SizeBytes",
                schema: "customers",
                table: "customer_documents",
                type: "bigint",
                nullable: false,
                comment: "Dosya boyutu (bayt).",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<string>(
                name: "OriginalFileName",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                comment: "Yüklenen dosyanın orijinal adı.",
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "ObjectKey",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Dosyanın nesne depolamadaki (MinIO/S3) benzersiz anahtarı.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "customers",
                table: "customer_documents",
                type: "integer",
                nullable: false,
                comment: "Belge türü (0: Fiyat Listesi / PriceList, 1: Teklif / Quotation, 2: Sözleşme / Contract, 3: Vergi Levhası / TaxPlate, 4: İmza Sirküleri / SignatureCircular, 5: Diğer / Other).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Belge hakkında kısa açıklama.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "customers",
                table: "customer_documents",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "ContentType",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Dosyanın MIME içerik tipi.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Görevi veya unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Surname",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "İlgili kişinin soyadı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "İlgili kişinin adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Gsm",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Cep telefonu numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "E-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Website",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Web sitesi adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Street",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Cadde / sokak adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true,
                comment: "5 haneli posta kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(5)",
                oldMaxLength: 5,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Telefon numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Neighborhood",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Mahalle adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Şube veya teslimat noktası adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Fax",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Faks numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "İletişim e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DoorNumber",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Daire / iç kapı numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: true,
                comment: "İlçe kimliği (system.districts.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: true,
                comment: "İl kimliği (system.cities.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BuildingNumber",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Bina / dış kapı numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Açık adres satırı.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "integer",
                nullable: false,
                comment: "Arayüzdeki görüntüleme sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Iban",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "character varying(34)",
                maxLength: 34,
                nullable: false,
                comment: "Carinin IBAN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(34)",
                oldMaxLength: 34);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Bağlı cari kimliği (customers.customers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "CurrencyType",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "BankName",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Banka adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA customers IS NULL;");
            migrationBuilder.AlterTable(
                name: "customers",
                schema: "customers",
                oldComment: "Cari hesap (müşteri / tedarikçi) ana kartları; vergi, iletişim, merkez adres ve sınıflandırma bilgilerini içerir.");

            migrationBuilder.AlterTable(
                name: "customer_numbers",
                schema: "customers",
                oldComment: "Cariye ait sektörel veya özel sicil/abone numaraları (TAPDK, MERSİS, EPDK vb.).");

            migrationBuilder.AlterTable(
                name: "customer_notes",
                schema: "customers",
                oldComment: "Cari kartına eklenen tarihçeli kullanıcı notları.");

            migrationBuilder.AlterTable(
                name: "customer_einvoice_aliases",
                schema: "customers",
                oldComment: "Carinin GİB e-Fatura ve e-İrsaliye posta kutusu (PK) etiket tanımları.");

            migrationBuilder.AlterTable(
                name: "customer_documents",
                schema: "customers",
                oldComment: "Cariye eklenen sözleşme, fiyat listesi, vergi levhası, imza sirküleri vb. dosya üst verileri (dosya içeriği MinIO/S3'te saklanır).");

            migrationBuilder.AlterTable(
                name: "customer_contacts",
                schema: "customers",
                oldComment: "Cari bünyesindeki yetkili/ilgili kişi kayıtları.");

            migrationBuilder.AlterTable(
                name: "customer_branches",
                schema: "customers",
                oldComment: "Cariye ait şube veya teslimat adresleri (irsaliye ve sevkiyat seçimi için).");

            migrationBuilder.AlterTable(
                name: "customer_bank_accounts",
                schema: "customers",
                oldComment: "Cari hesaba ait banka ve IBAN bilgileri (tedarikçi ödemeleri ve mutabakat için).");

            migrationBuilder.AlterColumn<string>(
                name: "Website",
                schema: "customers",
                table: "customers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Web sitesi adresi.");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Cari tipi (0: Müşteri / Customer, 1: Tedarikçi / Supplier, 2: Müşteri ve Tedarikçi / Both).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "TaxOfficeCode",
                schema: "customers",
                table: "customers",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "GİB vergi dairesi kodu (system.tax_offices.Code referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "TaxOffice",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Vergi dairesi adı.");

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Vergi kimlik numarası (VKN - 10 hane) veya T.C. kimlik numarası (TCKN - 11 hane).");

            migrationBuilder.AlterColumn<string>(
                name: "SurName",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Şahıs carilerde soyad.");

            migrationBuilder.AlterColumn<string>(
                name: "Street",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Cadde / sokak adı.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Cari durum (0: Aktif / Active, 1: Pasif / Passive, 2: Blokeli / Blocked).");

            migrationBuilder.AlterColumn<int>(
                name: "SalesDueDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Bu cariye kesilen satış faturaları için varsayılan vade (gün).");

            migrationBuilder.AlterColumn<int>(
                name: "PurchaseDueDays",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Bu cariden alınan alış faturaları için varsayılan vade (gün).");

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "customers",
                table: "customers",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(5)",
                oldMaxLength: 5,
                oldNullable: true,
                oldComment: "5 haneli posta kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "customers",
                table: "customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Telefon numarası.");

            migrationBuilder.AlterColumn<int>(
                name: "PartyType",
                schema: "customers",
                table: "customers",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Kişilik türü (1: Gerçek Kişi / Individual, 2: Tüzel Kişi / Entity).");

            migrationBuilder.AlterColumn<string>(
                name: "Neighborhood",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Mahalle adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "customers",
                table: "customers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Şahıs carilerde ad.");

            migrationBuilder.AlterColumn<string>(
                name: "Fax",
                schema: "customers",
                table: "customers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Faks numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "customers",
                table: "customers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "İletişim e-posta adresi.");

            migrationBuilder.AlterColumn<string>(
                name: "DoorNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Daire / iç kapı numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlçe kimliği (system.districts.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "customers",
                table: "customers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "Carinin tam ticari unvanı veya görünen adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "customers",
                table: "customers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Şirket içinde benzersiz cari hesap kodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İl kimliği (system.cities.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId3",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "3. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId2",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "2. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId1",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "1. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "BuildingNumber",
                schema: "customers",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Bina / dış kapı numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "customers",
                table: "customers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Açık adres satırı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "NumberType",
                schema: "customers",
                table: "customer_numbers",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Numara türü (1: TAPDK, 2: MERSİS, 3: EPDK, 4: Müşteri No / CustomerNo).");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "customers",
                table: "customer_numbers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "İlgili numara değeri veya açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_numbers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "customers",
                table: "customer_notes",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldComment: "Not metni.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "Date",
                schema: "customers",
                table: "customer_notes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Notun ilgili olduğu işlem/hatırlatma tarihi (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "customers",
                table: "customer_notes",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true,
                oldComment: "Kaydı oluşturan kullanıcı kimliği veya e-posta bilgisi.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "customers",
                table: "customer_notes",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Bu belge türü için varsayılan etiket olup olmadığı.");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentKind",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Belge türü (1: E-Fatura / EInvoice, 2: E-İrsaliye / EDespatch).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Alias",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "GİB posta kutusu (PK) veya gönderici birim etiketi (örn. urn:mail:defaultpk@...).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_einvoice_aliases",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ValidUntil",
                schema: "customers",
                table: "customer_documents",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true,
                oldComment: "Varsa belgenin geçerlilik bitiş tarihi (örn. sözleşme/yetki belgesi).");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldComment: "Belge başlığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<long>(
                name: "SizeBytes",
                schema: "customers",
                table: "customer_documents",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Dosya boyutu (bayt).");

            migrationBuilder.AlterColumn<string>(
                name: "OriginalFileName",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255,
                oldComment: "Yüklenen dosyanın orijinal adı.");

            migrationBuilder.AlterColumn<string>(
                name: "ObjectKey",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Dosyanın nesne depolamadaki (MinIO/S3) benzersiz anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "customers",
                table: "customer_documents",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Belge türü (0: Fiyat Listesi / PriceList, 1: Teklif / Quotation, 2: Sözleşme / Contract, 3: Vergi Levhası / TaxPlate, 4: İmza Sirküleri / SignatureCircular, 5: Diğer / Other).");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Belge hakkında kısa açıklama.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "customers",
                table: "customer_documents",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "ContentType",
                schema: "customers",
                table: "customer_documents",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Dosyanın MIME içerik tipi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Görevi veya unvanı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Surname",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "İlgili kişinin soyadı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "İlgili kişinin adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Gsm",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Cep telefonu numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "customers",
                table: "customer_contacts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "E-posta adresi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_contacts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Website",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Web sitesi adresi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Street",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Cadde / sokak adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(5)",
                oldMaxLength: 5,
                oldNullable: true,
                oldComment: "5 haneli posta kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Telefon numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Neighborhood",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Mahalle adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Şube veya teslimat noktası adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Fax",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Faks numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "İletişim e-posta adresi.");

            migrationBuilder.AlterColumn<string>(
                name: "DoorNumber",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Daire / iç kapı numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DistrictId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlçe kimliği (system.districts.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CityId",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İl kimliği (system.cities.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "BuildingNumber",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Bina / dış kapı numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "customers",
                table: "customer_branches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Açık adres satırı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_branches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Arayüzdeki görüntüleme sırası.");

            migrationBuilder.AlterColumn<string>(
                name: "Iban",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "character varying(34)",
                maxLength: 34,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(34)",
                oldMaxLength: 34,
                oldComment: "Carinin IBAN numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı cari kimliği (customers.customers.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "CurrencyType",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "BankName",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Banka adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "customers",
                table: "customer_bank_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
