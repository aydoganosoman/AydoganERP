using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EInvoice.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIncomingDespatchStockVoucherId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StockVoucherId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_incoming_despatches_StockVoucherId",
                schema: "einvoice",
                table: "incoming_despatches",
                column: "StockVoucherId",
                filter: "\"StockVoucherId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_incoming_despatches_StockVoucherId",
                schema: "einvoice",
                table: "incoming_despatches");

            migrationBuilder.DropColumn(
                name: "StockVoucherId",
                schema: "einvoice",
                table: "incoming_despatches");
        }
    }
}
