using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA shared IS 'Modüller arası ortak sınıflandırma tanımları (kategori, grup, klasör, etiket grubu ve etiketler).';"
            );
            migrationBuilder.AlterTable(
                name: "tags",
                schema: "shared",
                comment: "Belge ve finansal hareketlere çoklu olarak atanabilen renkli etiket tanımları.");

            migrationBuilder.AlterTable(
                name: "tag_groups",
                schema: "shared",
                comment: "Etiketlerin (Tag) ait olduğu grup ve kullanım alanı tanımları.");

            migrationBuilder.AlterTable(
                name: "groups",
                schema: "shared",
                comment: "Kategorileri modül kullanım alanına göre gruplayan üst sınıflandırma tanımları.");

            migrationBuilder.AlterTable(
                name: "folders",
                schema: "shared",
                comment: "Fatura, irsaliye ve ticari fişlerin arşivlenmesi/gruplanması için hiyerarşik klasör yapısı.");

            migrationBuilder.AlterTable(
                name: "categories",
                schema: "shared",
                comment: "Cari, ürün ve belgelerde ortak kullanılan hiyerarşik kategori ağacı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TagGroupId",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                comment: "Bağlı olduğu etiket grubu kimliği (shared.tag_groups.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "tags",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Etiket adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Color",
                schema: "shared",
                table: "tags",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true,
                comment: "Arayüz gösterim rengi (Hex kodu; örn. #FF5733).",
                oldClrType: typeof(string),
                oldType: "character varying(7)",
                oldMaxLength: 7,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "UsageArea",
                schema: "shared",
                table: "tag_groups",
                type: "integer",
                nullable: false,
                comment: "Bit maskesi olarak kullanım alanı (0: Hiçbiri / None, 1: Cari / Customer, 2: Stok / Stock, 4: Belge / Document; toplamlar birleşimi ifade eder).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "tag_groups",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "tag_groups",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Etiket grubu adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "tag_groups",
                type: "boolean",
                nullable: false,
                comment: "Etiket grubunun aktif olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "tag_groups",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "tag_groups",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "UsageArea",
                schema: "shared",
                table: "groups",
                type: "integer",
                nullable: false,
                comment: "Bit maskesi olarak kullanım alanı (0: Hiçbiri / None, 1: Cari / Customer, 2: Stok / Stock, 4: Belge / Document; toplamlar birleşimi ifade eder).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "groups",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "groups",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Kategori grubu adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "groups",
                type: "boolean",
                nullable: false,
                comment: "Grubun aktif olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "shared",
                table: "groups",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Grup açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "groups",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "groups",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ParentId",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: true,
                comment: "Üst klasör kimliği (shared.folders.Id); NULL ise kök klasördür.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "folders",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                comment: "Klasör adı.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "folders",
                type: "boolean",
                nullable: false,
                comment: "Klasörün aktif olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ParentId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: true,
                comment: "Hiyerarşideki üst kategori kimliği (shared.categories.Id); NULL ise kök kategoridir.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "categories",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Kategori adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "categories",
                type: "boolean",
                nullable: false,
                comment: "Kategorinin yeni kayıtlarda seçilebilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "GroupId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: true,
                comment: "Bağlı olduğu üst grup kimliği (shared.groups.Id); NULL ise tüm alanlarda önerilir.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "shared",
                table: "categories",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Kategori açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA shared IS NULL;");
            migrationBuilder.AlterTable(
                name: "tags",
                schema: "shared",
                oldComment: "Belge ve finansal hareketlere çoklu olarak atanabilen renkli etiket tanımları.");

            migrationBuilder.AlterTable(
                name: "tag_groups",
                schema: "shared",
                oldComment: "Etiketlerin (Tag) ait olduğu grup ve kullanım alanı tanımları.");

            migrationBuilder.AlterTable(
                name: "groups",
                schema: "shared",
                oldComment: "Kategorileri modül kullanım alanına göre gruplayan üst sınıflandırma tanımları.");

            migrationBuilder.AlterTable(
                name: "folders",
                schema: "shared",
                oldComment: "Fatura, irsaliye ve ticari fişlerin arşivlenmesi/gruplanması için hiyerarşik klasör yapısı.");

            migrationBuilder.AlterTable(
                name: "categories",
                schema: "shared",
                oldComment: "Cari, ürün ve belgelerde ortak kullanılan hiyerarşik kategori ağacı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TagGroupId",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı olduğu etiket grubu kimliği (shared.tag_groups.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "tags",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Etiket adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Color",
                schema: "shared",
                table: "tags",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(7)",
                oldMaxLength: 7,
                oldNullable: true,
                oldComment: "Arayüz gösterim rengi (Hex kodu; örn. #FF5733).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "tags",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "UsageArea",
                schema: "shared",
                table: "tag_groups",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Bit maskesi olarak kullanım alanı (0: Hiçbiri / None, 1: Cari / Customer, 2: Stok / Stock, 4: Belge / Document; toplamlar birleşimi ifade eder).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "tag_groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "tag_groups",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Etiket grubu adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "tag_groups",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Etiket grubunun aktif olup olmadığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "tag_groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "tag_groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "UsageArea",
                schema: "shared",
                table: "groups",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Bit maskesi olarak kullanım alanı (0: Hiçbiri / None, 1: Cari / Customer, 2: Stok / Stock, 4: Belge / Document; toplamlar birleşimi ifade eder).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "groups",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Kategori grubu adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "groups",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Grubun aktif olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "shared",
                table: "groups",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Grup açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "groups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ParentId",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Üst klasör kimliği (shared.folders.Id); NULL ise kök klasördür.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "folders",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldComment: "Klasör adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "folders",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Klasörün aktif olup olmadığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "folders",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ParentId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Hiyerarşideki üst kategori kimliği (shared.categories.Id); NULL ise kök kategoridir.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "shared",
                table: "categories",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Kategori adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "shared",
                table: "categories",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Kategorinin yeni kayıtlarda seçilebilir olup olmadığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "GroupId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Bağlı olduğu üst grup kimliği (shared.groups.Id); NULL ise tüm alanlarda önerilir.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "shared",
                table: "categories",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Kategori açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "shared",
                table: "categories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
