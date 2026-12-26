using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON COLUMN master.invitations.\"Assignments\" IS 'Davet kabul edildiğinde kullanıcıya atanacak şirket ve rol eşleşmeleri (JSON dizisi: CompanyId, RoleId).';"
            );
            migrationBuilder.AlterTable(
                name: "users",
                schema: "master",
                comment: "Platformdaki tüm kullanıcı hesapları (e-posta, parola özeti ve süper yönetici bayrağı).");

            migrationBuilder.AlterTable(
                name: "user_roles",
                schema: "master",
                comment: "Kullanıcılara kiracı veya belirli şirket kapsamında atanan roller.");

            migrationBuilder.AlterTable(
                name: "user_preferences",
                schema: "master",
                comment: "Kullanıcının kiracı veya şirket bazında saklanan arayüz ve tablo tercihleri (örn. sütun görünümü, filtreler).");

            migrationBuilder.AlterTable(
                name: "tenant_users",
                schema: "master",
                comment: "Kullanıcıların kiracılara üyelik ilişkisi ve üyelik durumu (çoktan çoğa bağlantı tablosu).");

            migrationBuilder.AlterTable(
                name: "roles",
                schema: "master",
                comment: "Kiracı bazında tanımlanan RBAC yetki rolleri (örn. Yönetici, Muhasebe, Depo Sorumlusu).");

            migrationBuilder.AlterTable(
                name: "role_permissions",
                schema: "master",
                comment: "Rollere atanmış yetki kodları eşleştirme tablosu (çoktan çoğa).");

            migrationBuilder.AlterTable(
                name: "permissions",
                schema: "master",
                comment: "Sistem genelinde sabit olarak tohumlanan (seed) atomik yetki kodları kataloğu.");

            migrationBuilder.AlterTable(
                name: "invitations",
                schema: "master",
                comment: "Kiracıya yeni kullanıcı davet etme kayıtları; tek kullanımlık belirteç özeti ve atanacak rol/şirket listesini tutar.");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                schema: "master",
                table: "users",
                type: "text",
                nullable: false,
                comment: "Güvenli algoritma ile özetlenmiş (hash) parola değeri.",
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<bool>(
                name: "IsGlobalSuperAdmin",
                schema: "master",
                table: "users",
                type: "boolean",
                nullable: false,
                comment: "Tüm kiracılara erişebilen platform süper yöneticisi olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "master",
                table: "users",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Kullanıcının benzersiz giriş e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "users",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "users",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                comment: "Kullanıcı kimliği (master.users.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                comment: "Atanan rol kimliği (master.roles.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: true,
                comment: "Rolün geçerli olduğu şirket kimliği (master.companies.Id); NULL ise tüm kiracı genelinde geçerlidir.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Value",
                schema: "master",
                table: "user_preferences",
                type: "jsonb",
                nullable: false,
                comment: "Tercih verisi (JSONB).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: false,
                comment: "Tercih sahibi kullanıcı kimliği (master.users.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "user_preferences",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Key",
                schema: "master",
                table: "user_preferences",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                comment: "Tercih anahtar adı (örn. table.invoices.columns).",
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: true,
                comment: "Şirkete özel tercih ise şirket kimliği; NULL ise kiracı genelinde geçerlidir.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "master",
                table: "tenant_users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Kiracı üyelik durumu (örn. Active, Suspended, Invited).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "master",
                table: "tenant_users",
                type: "uuid",
                nullable: false,
                comment: "Üye kullanıcı kimliği (master.users.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_users",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "roles",
                type: "uuid",
                nullable: true,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "master",
                table: "roles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Rolün kiracı içindeki benzersiz adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "roles",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "PermissionCode",
                schema: "master",
                table: "role_permissions",
                type: "character varying(100)",
                nullable: false,
                comment: "Atanan yetki kodu (master.permissions.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(100)");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                schema: "master",
                table: "role_permissions",
                type: "uuid",
                nullable: false,
                comment: "Rol kimliği (master.roles.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "master",
                table: "permissions",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "Yetkinin ne işe yaradığını açıklayan metin.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "master",
                table: "permissions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Yetkinin benzersiz kodu (örn. finance.invoices.read, inventory.warehouses.manage).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "TokenHash",
                schema: "master",
                table: "invitations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                comment: "Davet bağlantısındaki tek kullanımlık anahtarın SHA-256 özeti.",
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "invitations",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "RevokedAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Davetin yönetici tarafından iptal edildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InvitedByUserId",
                schema: "master",
                table: "invitations",
                type: "uuid",
                nullable: false,
                comment: "Daveti oluşturan kullanıcı kimliği (master.users.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Davetin son geçerlilik zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "master",
                table: "invitations",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Davet gönderilen kişinin e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AcceptedAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Davetin kabul edilip üyeliğe dönüştüğü zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "invitations",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON COLUMN master.invitations.\"Assignments\" IS NULL;");
            migrationBuilder.AlterTable(
                name: "users",
                schema: "master",
                oldComment: "Platformdaki tüm kullanıcı hesapları (e-posta, parola özeti ve süper yönetici bayrağı).");

            migrationBuilder.AlterTable(
                name: "user_roles",
                schema: "master",
                oldComment: "Kullanıcılara kiracı veya belirli şirket kapsamında atanan roller.");

            migrationBuilder.AlterTable(
                name: "user_preferences",
                schema: "master",
                oldComment: "Kullanıcının kiracı veya şirket bazında saklanan arayüz ve tablo tercihleri (örn. sütun görünümü, filtreler).");

            migrationBuilder.AlterTable(
                name: "tenant_users",
                schema: "master",
                oldComment: "Kullanıcıların kiracılara üyelik ilişkisi ve üyelik durumu (çoktan çoğa bağlantı tablosu).");

            migrationBuilder.AlterTable(
                name: "roles",
                schema: "master",
                oldComment: "Kiracı bazında tanımlanan RBAC yetki rolleri (örn. Yönetici, Muhasebe, Depo Sorumlusu).");

            migrationBuilder.AlterTable(
                name: "role_permissions",
                schema: "master",
                oldComment: "Rollere atanmış yetki kodları eşleştirme tablosu (çoktan çoğa).");

            migrationBuilder.AlterTable(
                name: "permissions",
                schema: "master",
                oldComment: "Sistem genelinde sabit olarak tohumlanan (seed) atomik yetki kodları kataloğu.");

            migrationBuilder.AlterTable(
                name: "invitations",
                schema: "master",
                oldComment: "Kiracıya yeni kullanıcı davet etme kayıtları; tek kullanımlık belirteç özeti ve atanacak rol/şirket listesini tutar.");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                schema: "master",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldComment: "Güvenli algoritma ile özetlenmiş (hash) parola değeri.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsGlobalSuperAdmin",
                schema: "master",
                table: "users",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Tüm kiracılara erişebilen platform süper yöneticisi olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "master",
                table: "users",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Kullanıcının benzersiz giriş e-posta adresi.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "users",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kullanıcı kimliği (master.users.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Atanan rol kimliği (master.roles.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Rolün geçerli olduğu şirket kimliği (master.companies.Id); NULL ise tüm kiracı genelinde geçerlidir.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Value",
                schema: "master",
                table: "user_preferences",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "Tercih verisi (JSONB).");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Tercih sahibi kullanıcı kimliği (master.users.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "master",
                table: "user_preferences",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Key",
                schema: "master",
                table: "user_preferences",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120,
                oldComment: "Tercih anahtar adı (örn. table.invoices.columns).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Şirkete özel tercih ise şirket kimliği; NULL ise kiracı genelinde geçerlidir.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "user_preferences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "master",
                table: "tenant_users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Kiracı üyelik durumu (örn. Active, Suspended, Invited).");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "master",
                table: "tenant_users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Üye kullanıcı kimliği (master.users.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "tenant_users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "roles",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "master",
                table: "roles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Rolün kiracı içindeki benzersiz adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "roles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "PermissionCode",
                schema: "master",
                table: "role_permissions",
                type: "character varying(100)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldComment: "Atanan yetki kodu (master.permissions.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                schema: "master",
                table: "role_permissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Rol kimliği (master.roles.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "master",
                table: "permissions",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "Yetkinin ne işe yaradığını açıklayan metin.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "master",
                table: "permissions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Yetkinin benzersiz kodu (örn. finance.invoices.read, inventory.warehouses.manage).");

            migrationBuilder.AlterColumn<string>(
                name: "TokenHash",
                schema: "master",
                table: "invitations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldComment: "Davet bağlantısındaki tek kullanımlık anahtarın SHA-256 özeti.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "master",
                table: "invitations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "RevokedAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Davetin yönetici tarafından iptal edildiği zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvitedByUserId",
                schema: "master",
                table: "invitations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Daveti oluşturan kullanıcı kimliği (master.users.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Davetin son geçerlilik zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "master",
                table: "invitations",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Davet gönderilen kişinin e-posta adresi.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AcceptedAt",
                schema: "master",
                table: "invitations",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Davetin kabul edilip üyeliğe dönüştüğü zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "master",
                table: "invitations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
