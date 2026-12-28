using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyBanksAndAccountDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterTable(
                name: "financial_accounts",
                schema: "finance",
                comment: "Şirketin nakit kasa, banka, POS, kredi kartı, yemek kartı ve çek/senet hesap tanımları ve anlık bakiyeleri.",
                oldComment: "Şirketin nakit kasa, banka, POS, kredi kartı ve yemek kartı hesap tanımları ve anlık bakiyeleri.");

            migrationBuilder.AlterColumn<int>(
                name: "AccountType",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: false,
                comment: "Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard, 5: Tahsil Çek/Senet / CheckCollection, 6: Teminat Çek/Senet / CheckCollateral).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard).");

            migrationBuilder.AddColumn<Guid>(
                name: "BankProfileId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: true,
                comment: "Bağlı ana banka kartı kimliği (finance.company_banks.Id referansı).");

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                schema: "finance",
                table: "financial_accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                comment: "Kendi şubesi, hesap türü ve para birimi için varsayılan hesap olup olmadığı.");

            migrationBuilder.CreateTable(
                name: "company_banks",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BankCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, comment: "TCMB banka kodu (şirket içinde benzersiz; system.banks.Code referansı)."),
                    BankName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Banka adı."),
                    BranchName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Çalışılan ana şube adı."),
                    BranchCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Şube kodu."),
                    OfficerName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Banka müşteri temsilcisi / yetkili adı."),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "Şube veya yetkili telefon numarası."),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Şube veya yetkili e-posta adresi."),
                    CreditLimit = table.Column<decimal>(type: "numeric(18,2)", nullable: false, comment: "Banka genel kredi limiti."),
                    PosLimit = table.Column<decimal>(type: "numeric(18,2)", nullable: false, comment: "Banka genel POS işlem limiti."),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, comment: "Banka kartı notları."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "Banka kartının aktif olup olmadığı."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_company_banks", x => x.Id);
                },
                comment: "Şirketin çalıştığı ana banka kartları (şube, yetkili, kredi/POS limitleri); alt hesap, POS, kart ve çek/senet hesaplarını gruplar.");

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_BankProfileId",
                schema: "finance",
                table: "financial_accounts",
                column: "BankProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_BranchId_AccountType_~",
                schema: "finance",
                table: "financial_accounts",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "AccountType", "Currency" },
                unique: true,
                filter: "\"IsDefault\" = true")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_company_banks_TenantId_CompanyId_BankCode",
                schema: "finance",
                table: "company_banks",
                columns: new[] { "TenantId", "CompanyId", "BankCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_company_banks_TenantId_CompanyId_Id",
                schema: "finance",
                table: "company_banks",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_financial_accounts_company_banks_BankProfileId",
                schema: "finance",
                table: "financial_accounts",
                column: "BankProfileId",
                principalSchema: "finance",
                principalTable: "company_banks",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.EnableCompanyRls("finance", "company_banks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_financial_accounts_company_banks_BankProfileId",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropTable(
                name: "company_banks",
                schema: "finance");

            migrationBuilder.DropIndex(
                name: "IX_financial_accounts_BankProfileId",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_BranchId_AccountType_~",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropColumn(
                name: "BankProfileId",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.AlterTable(
                name: "financial_accounts",
                schema: "finance",
                comment: "Şirketin nakit kasa, banka, POS, kredi kartı ve yemek kartı hesap tanımları ve anlık bakiyeleri.",
                oldComment: "Şirketin nakit kasa, banka, POS, kredi kartı, yemek kartı ve çek/senet hesap tanımları ve anlık bakiyeleri.");

            migrationBuilder.AlterColumn<int>(
                name: "AccountType",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: false,
                comment: "Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard, 5: Tahsil Çek/Senet / CheckCollection, 6: Teminat Çek/Senet / CheckCollateral).");
        }
    }
}
