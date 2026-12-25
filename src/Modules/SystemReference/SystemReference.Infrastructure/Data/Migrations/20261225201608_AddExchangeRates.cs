using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExchangeRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exchange_rates",
                schema: "system",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RateDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Unit = table.Column<int>(type: "integer", nullable: false),
                    ForexBuying = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    ForexSelling = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    BanknoteBuying = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    BanknoteSelling = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FetchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exchange_rates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_CurrencyCode_RateDate",
                schema: "system",
                table: "exchange_rates",
                columns: new[] { "CurrencyCode", "RateDate" });

            migrationBuilder.CreateIndex(
                name: "IX_exchange_rates_RateDate_CurrencyCode_Source",
                schema: "system",
                table: "exchange_rates",
                columns: new[] { "RateDate", "CurrencyCode", "Source" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exchange_rates",
                schema: "system");
        }
    }
}
