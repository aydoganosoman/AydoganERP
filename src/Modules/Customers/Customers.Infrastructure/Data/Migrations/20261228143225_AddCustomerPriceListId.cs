using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Customers.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerPriceListId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PriceListId",
                schema: "customers",
                table: "customers",
                type: "uuid",
                nullable: true,
                comment: "Carinin varsayılan fiyat listesi kimliği (inventory.price_lists.Id referansı; modüller arası gevşek bağlı).");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceListId",
                schema: "customers",
                table: "customers");
        }
    }
}
