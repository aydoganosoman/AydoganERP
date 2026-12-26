using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "branches",
                schema: "master",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Şirket içinde benzersiz şube kodu (örn. MERKEZ, IST-01)."),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Şube veya işyerinin görünen adı."),
                    Type = table.Column<int>(type: "integer", nullable: false, comment: "Şube türü (0: Merkez / Headquarters, 1: Şube / Branch, 2: Mağaza / Store, 3: Fabrika / Factory, 4: Ofis / Office, 5: Bayi / Dealer)."),
                    Status = table.Column<int>(type: "integer", nullable: false, comment: "Şube durumu (0: Aktif / Active, 1: Pasif / Passive)."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "Şirketin varsayılan şubesi olup olmadığı (şirket başına en fazla 1 adet true)."),
                    CityId = table.Column<Guid>(type: "uuid", nullable: true, comment: "İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı)."),
                    DistrictId = table.Column<Guid>(type: "uuid", nullable: true, comment: "İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı)."),
                    AddressLine = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Şubenin açık adresi."),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Şube telefon numarası."),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Şube e-posta adresi."),
                    ManagerName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Şube sorumlusu / müdür adı."),
                    Version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L, comment: "Outbox/Inbox snapshot senkronizasyonu için artan sürüm numarası."),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_branches_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "master",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Şirketlere bağlı şube / işyeri kartları. Operasyonel veriler TenantId + CompanyId + BranchId ile şube bazında izole edilir.");

            migrationBuilder.CreateIndex(
                name: "IX_branches_CompanyId",
                schema: "master",
                table: "branches",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_branches_TenantId_CompanyId",
                schema: "master",
                table: "branches",
                columns: new[] { "TenantId", "CompanyId" },
                unique: true,
                filter: "\"IsDefault\"");

            migrationBuilder.CreateIndex(
                name: "IX_branches_TenantId_CompanyId_Code",
                schema: "master",
                table: "branches",
                columns: new[] { "TenantId", "CompanyId", "Code" },
                unique: true);

            // Deterministic MERKEZ branch IDs match app_db module migration backfills without cross-DB joins.
            migrationBuilder.Sql("""
                INSERT INTO master.branches ("Id", "TenantId", "CompanyId", "Code", "Name", "Type", "Status", "IsDefault", "Version", "CreatedAt", "UpdatedAt")
                SELECT md5('aydogan-default-branch:' || c."Id"::text)::uuid,
                       c."TenantId", c."Id", 'MERKEZ', 'Merkez Şube', 0, 0, true, 1, now(), now()
                FROM master.companies c
                WHERE NOT EXISTS (SELECT 1 FROM master.branches b WHERE b."CompanyId" = c."Id");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "branches",
                schema: "master");
        }
    }
}
