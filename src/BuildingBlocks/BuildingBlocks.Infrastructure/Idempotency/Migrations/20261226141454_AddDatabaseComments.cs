using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingBlocks.Infrastructure.Idempotency.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA idempotency IS 'HTTP Idempotency-Key tekrar istek koruması ve önbelleğe alınmış yanıt kayıtları.';"
            );
            migrationBuilder.AlterTable(
                name: "idempotency_records",
                schema: "idempotency",
                comment: "HTTP Idempotency-Key kayıtları; kritik POST/PATCH isteklerinin ağ tekrarında veya çift tıklamada ikinci kez çalıştırılmasını önleyip ilk yanıtı yeniden döndürür.");

            migrationBuilder.AlterColumn<short>(
                name: "Status",
                schema: "idempotency",
                table: "idempotency_records",
                type: "smallint",
                nullable: false,
                comment: "İstek işlenme durumu (0: İşleniyor / InProgress, 1: Tamamlandı / Completed).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<string>(
                name: "ScopeKey",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                comment: "Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.",
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<int>(
                name: "ResponseStatusCode",
                schema: "idempotency",
                table: "idempotency_records",
                type: "integer",
                nullable: true,
                comment: "Kaydedilen HTTP yanıt durum kodu (örn. 200, 201, 400).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ResponseContentType",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Kaydedilen HTTP yanıtının Content-Type başlığı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ResponseBody",
                schema: "idempotency",
                table: "idempotency_records",
                type: "text",
                nullable: true,
                comment: "Tekrar eden isteklerde aynı sonucu döndürmek için saklanan HTTP yanıt gövdesi.",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RequestHash",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                comment: "İstek gövdesinin SHA-256 özeti; aynı anahtarla farklı gövde gönderilmesini tespit etmek için kullanılır.",
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "Path",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                comment: "İstek yapılan API uç noktası yolu.",
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "Method",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "HTTP metodu (örn. POST, PATCH).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockExpiresAtUtc",
                schema: "idempotency",
                table: "idempotency_records",
                type: "timestamp with time zone",
                nullable: false,
                comment: "İşleniyor (InProgress) durumundaki kaydın kilidinin düşeceği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "IdempotencyKey",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                comment: "İstemcinin gönderdiği benzersiz Idempotency-Key başlık değeri (genellikle UUID v4).",
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAtUtc",
                schema: "idempotency",
                table: "idempotency_records",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın temizleme servisi tarafından silinebileceği son geçerlilik zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "idempotency",
                table: "idempotency_records",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "idempotency",
                table: "idempotency_records",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA idempotency IS NULL;");
            migrationBuilder.AlterTable(
                name: "idempotency_records",
                schema: "idempotency",
                oldComment: "HTTP Idempotency-Key kayıtları; kritik POST/PATCH isteklerinin ağ tekrarında veya çift tıklamada ikinci kez çalıştırılmasını önleyip ilk yanıtı yeniden döndürür.");

            migrationBuilder.AlterColumn<short>(
                name: "Status",
                schema: "idempotency",
                table: "idempotency_records",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "İstek işlenme durumu (0: İşleniyor / InProgress, 1: Tamamlandı / Completed).");

            migrationBuilder.AlterColumn<string>(
                name: "ScopeKey",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120,
                oldComment: "Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "ResponseStatusCode",
                schema: "idempotency",
                table: "idempotency_records",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Kaydedilen HTTP yanıt durum kodu (örn. 200, 201, 400).");

            migrationBuilder.AlterColumn<string>(
                name: "ResponseContentType",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Kaydedilen HTTP yanıtının Content-Type başlığı.");

            migrationBuilder.AlterColumn<string>(
                name: "ResponseBody",
                schema: "idempotency",
                table: "idempotency_records",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComment: "Tekrar eden isteklerde aynı sonucu döndürmek için saklanan HTTP yanıt gövdesi.");

            migrationBuilder.AlterColumn<string>(
                name: "RequestHash",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldComment: "İstek gövdesinin SHA-256 özeti; aynı anahtarla farklı gövde gönderilmesini tespit etmek için kullanılır.");

            migrationBuilder.AlterColumn<string>(
                name: "Path",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300,
                oldComment: "İstek yapılan API uç noktası yolu.");

            migrationBuilder.AlterColumn<string>(
                name: "Method",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "HTTP metodu (örn. POST, PATCH).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockExpiresAtUtc",
                schema: "idempotency",
                table: "idempotency_records",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "İşleniyor (InProgress) durumundaki kaydın kilidinin düşeceği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "IdempotencyKey",
                schema: "idempotency",
                table: "idempotency_records",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldComment: "İstemcinin gönderdiği benzersiz Idempotency-Key başlık değeri (genellikle UUID v4).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAtUtc",
                schema: "idempotency",
                table: "idempotency_records",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın temizleme servisi tarafından silinebileceği son geçerlilik zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "idempotency",
                table: "idempotency_records",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "idempotency",
                table: "idempotency_records",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
