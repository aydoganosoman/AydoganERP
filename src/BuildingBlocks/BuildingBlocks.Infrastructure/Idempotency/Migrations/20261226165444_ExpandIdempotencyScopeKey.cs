using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingBlocks.Infrastructure.Idempotency.Migrations
{
    /// <inheritdoc />
    public partial class ExpandIdempotencyScopeKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ScopeKey",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                comment: "Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.",
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120,
                oldComment: "Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ScopeKey",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                comment: "Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldComment: "Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.");
        }
    }
}
