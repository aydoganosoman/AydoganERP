using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseCoordinatesAndPlaceIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CityId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: true,
                comment: "Deponun bulunduğu il referans kimliği (system.cities.Id).");

            migrationBuilder.AddColumn<Guid>(
                name: "DistrictId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: true,
                comment: "Deponun bulunduğu ilçe referans kimliği (system.districts.Id).");

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                schema: "inventory",
                table: "warehouses",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true,
                comment: "Depo coğrafi enlem koordinatı (WGS84, -90..90).");

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                schema: "inventory",
                table: "warehouses",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true,
                comment: "Depo coğrafi boylam koordinatı (WGS84, -180..180).");

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                schema: "inventory",
                table: "warehouse_locations",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true,
                comment: "Lokasyon coğrafi enlem koordinatı (WGS84, -90..90).");

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                schema: "inventory",
                table: "warehouse_locations",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true,
                comment: "Lokasyon coğrafi boylam koordinatı (WGS84, -180..180).");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CityId",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "Latitude",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "Longitude",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "Latitude",
                schema: "inventory",
                table: "warehouse_locations");

            migrationBuilder.DropColumn(
                name: "Longitude",
                schema: "inventory",
                table: "warehouse_locations");
        }
    }
}
