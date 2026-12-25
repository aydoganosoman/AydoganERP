using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBanks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "banks",
                schema: "system",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AcquirerId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CardNetwork = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_banks", x => x.Code);
                });

            migrationBuilder.InsertData(
                schema: "system",
                table: "banks",
                columns: new[] { "Code", "AcquirerId", "CardNetwork", "IsActive", "Kind", "Name", "SortOrder" },
                values: new object[,]
                {
                    { "0010", "000010", "Bankkart", true, 0, "Ziraat Bankası", 10 },
                    { "0012", "000012", "Paraf", true, 0, "Halkbank", 20 },
                    { "0015", "000015", "World", true, 0, "VakıfBank", 30 },
                    { "0032", "000032", "Bonus", true, 0, "TEB", 40 },
                    { "0046", "000046", "Axess", true, 0, "Akbank", 50 },
                    { "0059", "000059", "Bonus", true, 0, "Şekerbank", 60 },
                    { "0062", "000062", "Bonus", true, 0, "Garanti BBVA", 70 },
                    { "0064", "000064", "Maximum", true, 0, "İş Bankası", 80 },
                    { "0067", "000067", "World", true, 0, "Yapı Kredi", 90 },
                    { "0099", "000099", "Bonus", true, 0, "ING Bank", 100 },
                    { "0111", "000111", "CardFinans", true, 0, "QNB Finansbank", 110 },
                    { "0134", "000134", "Bonus", true, 0, "DenizBank", 120 },
                    { "0203", "000203", "World", true, 0, "Albaraka Türk", 140 },
                    { "0205", "000205", "Sağlam Kart", true, 0, "Kuveyt Türk", 130 },
                    { "0206", "000206", "Happy Card", true, 0, "Türkiye Finans", 150 },
                    { "EDENRED", null, "Ticket", true, 1, "Edenred (Ticket)", 180 },
                    { "METROPOL", null, "Metropol", true, 1, "Metropol", 200 },
                    { "MULTINET", null, "Multinet", true, 1, "Multinet", 160 },
                    { "PLUXEE", null, "Pluxee", true, 1, "Pluxee (Sodexo)", 170 },
                    { "SETCARD", null, "Setcard", true, 1, "Setcard", 190 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_banks_Kind",
                schema: "system",
                table: "banks",
                column: "Kind");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "banks",
                schema: "system");
        }
    }
}
