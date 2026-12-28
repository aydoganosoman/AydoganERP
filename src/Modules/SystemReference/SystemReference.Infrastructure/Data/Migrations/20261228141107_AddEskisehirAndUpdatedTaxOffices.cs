using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEskisehirAndUpdatedTaxOffices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "system",
                table: "tax_offices",
                columns: new[] { "Code", "CityName", "CityPlateCode", "Name" },
                values: new object[,]
                {
                    { "026102", "Eskişehir", "26", "Mahmudiye Malmüdürlüğü" },
                    { "026103", "Eskişehir", "26", "Mihalıççık Malmüdürlüğü" },
                    { "026104", "Eskişehir", "26", "Sarıcakaya Malmüdürlüğü" },
                    { "026105", "Eskişehir", "26", "Seyitgazi Malmüdürlüğü" },
                    { "026107", "Eskişehir", "26", "Alpu Malmüdürlüğü" },
                    { "026108", "Eskişehir", "26", "Beylikova Malmüdürlüğü" },
                    { "026109", "Eskişehir", "26", "İnönü Malmüdürlüğü" },
                    { "026110", "Eskişehir", "26", "Günyüzü Malmüdürlüğü" },
                    { "026111", "Eskişehir", "26", "Han Malmüdürlüğü" },
                    { "026112", "Eskişehir", "26", "Mihalgazi Malmüdürlüğü" },
                    { "026201", "Eskişehir", "26", "Çifteler" },
                    { "026202", "Eskişehir", "26", "Sivrihisar" },
                    { "026250", "Eskişehir", "26", "Eskişehir" },
                    { "026252", "Eskişehir", "26", "Yunusemre" },
                    { "026253", "Eskişehir", "26", "2 Eylül" },
                    { "026254", "Eskişehir", "26", "Battalgazi" },
                    { "026255", "Eskişehir", "26", "Taşbaşı" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026102");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026103");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026104");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026105");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026107");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026108");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026109");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026110");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026111");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026112");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026201");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026202");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026250");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026252");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026253");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026254");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "tax_offices",
                keyColumn: "Code",
                keyValue: "026255");
        }
    }
}
