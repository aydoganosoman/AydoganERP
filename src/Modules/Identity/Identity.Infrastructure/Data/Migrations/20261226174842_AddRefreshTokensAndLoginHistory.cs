using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRefreshTokensAndLoginHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginAt",
                schema: "master",
                table: "users",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Kullanıcının en son başarılı giriş yaptığı zaman (UTC).");

            migrationBuilder.AddColumn<string>(
                name: "LastLoginDevice",
                schema: "master",
                table: "users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                comment: "Kullanıcının en son başarılı giriş yaptığı cihaz/tarayıcı bilgisi.");

            migrationBuilder.AddColumn<string>(
                name: "LastLoginIp",
                schema: "master",
                table: "users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                comment: "Kullanıcının en son başarılı giriş yaptığı IP adresi.");

            migrationBuilder.AddColumn<string>(
                name: "LastLoginUserAgent",
                schema: "master",
                table: "users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                comment: "Kullanıcının en son başarılı giriş yaptığı ham User-Agent başlığı.");

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                schema: "master",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Oturum sahibi kullanıcı kimliği (master.users.Id)."),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Aynı giriş zincirine ait yenileme belirteci ailesi kimliği (tekrar kullanım tespiti için)."),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "İstemciye verilen yenileme belirtecinin SHA-256 özeti."),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Yenileme belirtecinin son geçerlilik zamanı (UTC)."),
                    LastUsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Yenileme belirtecinin en son kullanıldığı zaman (UTC)."),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Yenileme belirtecinin iptal edildiği veya döndürüldüğü zaman (UTC)."),
                    RevokedReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "İptal nedeni (örn. Rotated, Logout, ReuseDetected, AccountSuspended)."),
                    ReplacedByTokenId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Rotasyon sonrası yerini alan yeni yenileme belirteci kimliği."),
                    CreatedByIp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Yenileme belirtecinin oluşturulduğu IP adresi."),
                    LastUsedByIp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Yenileme belirtecinin en son kullanıldığı IP adresi."),
                    DeviceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Oturuma ait cihaz/tarayıcı adı."),
                    UserAgent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true, comment: "Oturumu oluşturan veya yenileyen ham User-Agent başlığı.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "master",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Kullanıcıların rotasyon destekli yenileme belirteçleri (refresh token) ve aktif oturum kayıtları.");

            migrationBuilder.CreateTable(
                name: "user_login_histories",
                schema: "master",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Eşleşen kullanıcı kimliği (master.users.Id); bilinmeyen e-posta denemelerinde NULL."),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Giriş denemesinde kullanılan normalize edilmiş e-posta adresi."),
                    IsSuccess = table.Column<bool>(type: "boolean", nullable: false, comment: "Giriş denemesinin başarılı olup olmadığı."),
                    FailureReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Başarısız giriş nedeni (örn. UserNotFound, InvalidCredentials)."),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Giriş denemesinin gerçekleştiği zaman (UTC)."),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Giriş denemesinin yapıldığı IP adresi."),
                    DeviceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Giriş denemesine ait cihaz/tarayıcı bilgisi."),
                    UserAgent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true, comment: "Giriş denemesine ait ham User-Agent başlığı."),
                    RefreshTokenId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Başarılı girişte üretilen yenileme belirteci kimliği (master.refresh_tokens.Id).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_login_histories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_login_histories_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "master",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Kullanıcıların başarılı ve başarısız giriş denemelerinin denetim (audit) geçmişi.");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_FamilyId",
                schema: "master",
                table: "refresh_tokens",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_TokenHash",
                schema: "master",
                table: "refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId_RevokedAt_ExpiresAt",
                schema: "master",
                table: "refresh_tokens",
                columns: new[] { "UserId", "RevokedAt", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_user_login_histories_Email_OccurredAt",
                schema: "master",
                table: "user_login_histories",
                columns: new[] { "Email", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_user_login_histories_UserId_OccurredAt",
                schema: "master",
                table: "user_login_histories",
                columns: new[] { "UserId", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "refresh_tokens",
                schema: "master");

            migrationBuilder.DropTable(
                name: "user_login_histories",
                schema: "master");

            migrationBuilder.DropColumn(
                name: "LastLoginAt",
                schema: "master",
                table: "users");

            migrationBuilder.DropColumn(
                name: "LastLoginDevice",
                schema: "master",
                table: "users");

            migrationBuilder.DropColumn(
                name: "LastLoginIp",
                schema: "master",
                table: "users");

            migrationBuilder.DropColumn(
                name: "LastLoginUserAgent",
                schema: "master",
                table: "users");
        }
    }
}
