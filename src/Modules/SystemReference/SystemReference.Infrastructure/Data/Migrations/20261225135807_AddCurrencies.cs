using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCurrencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "currencies",
                schema: "system",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_currencies", x => x.Code);
                });

            migrationBuilder.InsertData(
                schema: "system",
                table: "currencies",
                columns: new[] { "Code", "IsActive", "Name", "SortOrder", "Symbol" },
                values: new object[,]
                {
                    { "AED", true, "BAE Dirhemi", 130, "د.إ" },
                    { "AUD", true, "Avustralya Doları", 70, "A$" },
                    { "AZN", true, "Azerbaycan Manatı", 200, "₼" },
                    { "BGN", true, "Bulgar Levası", 180, "лв" },
                    { "BHD", true, "Bahreyn Dinarı", 250, "BD" },
                    { "BRL", true, "Brezilya Reali", 320, "R$" },
                    { "CAD", true, "Kanada Doları", 60, "C$" },
                    { "CHF", true, "İsviçre Frangı", 50, "CHF" },
                    { "CNY", true, "Çin Yuanı", 160, "¥" },
                    { "CZK", true, "Çek Korunası", 220, "Kč" },
                    { "DKK", true, "Danimarka Kronu", 90, "kr" },
                    { "EGP", true, "Mısır Lirası", 450, "E£" },
                    { "EUR", true, "Euro", 30, "€" },
                    { "GBP", true, "İngiliz Sterlini", 40, "£" },
                    { "GEL", true, "Gürcistan Larisi", 420, "₾" },
                    { "HKD", true, "Hong Kong Doları", 360, "HK$" },
                    { "HUF", true, "Macar Forinti", 230, "Ft" },
                    { "IDR", true, "Endonezya Rupiahı", 400, "Rp" },
                    { "ILS", true, "İsrail Şekeli", 280, "₪" },
                    { "INR", true, "Hindistan Rupisi", 290, "₹" },
                    { "IRR", true, "İran Riyali", 310, "﷼" },
                    { "JOD", true, "Ürdün Dinarı", 270, "JD" },
                    { "JPY", true, "Japon Yeni", 80, "¥" },
                    { "KRW", true, "Güney Kore Wonu", 240, "₩" },
                    { "KWD", true, "Kuveyt Dinarı", 140, "KD" },
                    { "KZT", true, "Kazakistan Tengesi", 430, "₸" },
                    { "MXN", true, "Meksika Pesosu", 330, "MX$" },
                    { "MYR", true, "Malezya Ringgiti", 390, "RM" },
                    { "NOK", true, "Norveç Kronu", 110, "kr" },
                    { "NZD", true, "Yeni Zelanda Doları", 370, "NZ$" },
                    { "OMR", true, "Umman Riyali", 260, "OMR" },
                    { "PKR", true, "Pakistan Rupisi", 300, "₨" },
                    { "PLN", true, "Polonya Zlotisi", 210, "zł" },
                    { "QAR", true, "Katar Riyali", 150, "QR" },
                    { "RON", true, "Rumen Leyi", 190, "lei" },
                    { "RUB", true, "Rus Rublesi", 170, "₽" },
                    { "SAR", true, "Suudi Arabistan Riyali", 120, "﷼" },
                    { "SEK", true, "İsveç Kronu", 100, "kr" },
                    { "SGD", true, "Singapur Doları", 350, "S$" },
                    { "THB", true, "Tayland Bahtı", 380, "฿" },
                    { "TRY", true, "Türk Lirası", 10, "₺" },
                    { "UAH", true, "Ukrayna Grivnası", 410, "₴" },
                    { "USD", true, "ABD Doları", 20, "$" },
                    { "UZS", true, "Özbekistan Somu", 440, "so'm" },
                    { "ZAR", true, "Güney Afrika Randı", 340, "R" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "currencies",
                schema: "system");
        }
    }
}
