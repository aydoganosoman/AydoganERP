using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EInvoice.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IncomingInvoicePurchaseLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseInvoiceId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_incoming_invoices_PurchaseInvoiceId",
                schema: "einvoice",
                table: "incoming_invoices",
                column: "PurchaseInvoiceId",
                filter: "\"PurchaseInvoiceId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_incoming_invoices_PurchaseInvoiceId",
                schema: "einvoice",
                table: "incoming_invoices");

            migrationBuilder.DropColumn(
                name: "PurchaseInvoiceId",
                schema: "einvoice",
                table: "incoming_invoices");
        }
    }
}
