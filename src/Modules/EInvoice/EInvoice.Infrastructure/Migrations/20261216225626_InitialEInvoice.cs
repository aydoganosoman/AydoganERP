using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EInvoice.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialEInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "einvoice");

            migrationBuilder.CreateTable(
                name: "submissions",
                schema: "einvoice",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Ettn = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DocumentKind = table.Column<int>(type: "integer", nullable: false),
                    AwaitsBuyerAnswer = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProviderStatus = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ProviderReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Detail = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    SendAttempts = table.Column<int>(type: "integer", nullable: false),
                    StatusChecks = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LeasedUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    QueuedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastCheckedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_submissions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_submissions_Ettn",
                schema: "einvoice",
                table: "submissions",
                column: "Ettn",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_submissions_NextAttemptAt",
                schema: "einvoice",
                table: "submissions",
                column: "NextAttemptAt",
                filter: "\"NextAttemptAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_submissions_TenantId_CompanyId_Id",
                schema: "einvoice",
                table: "submissions",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_submissions_TenantId_CompanyId_InvoiceId",
                schema: "einvoice",
                table: "submissions",
                columns: new[] { "TenantId", "CompanyId", "InvoiceId" },
                unique: true);

            migrationBuilder.EnableCompanyRls("einvoice", "submissions");

            // The background sender must find due work across companies, which RLS hides from the app role.
            // This function hands out only ids and leases them; the work itself runs under each company's RLS.
            // SECURITY DEFINER lets it see past RLS, so its owner (the migrations role) must bypass RLS.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF NOT (SELECT rolsuper OR rolbypassrls FROM pg_roles WHERE rolname = current_user) THEN
                        RAISE EXCEPTION 'The migrations role must be a superuser or have BYPASSRLS to own einvoice.claim_due_submissions.';
                    END IF;
                END $$;
                """);
            migrationBuilder.Sql("""
                CREATE FUNCTION einvoice.claim_due_submissions(batch_size integer, lease_seconds integer)
                RETURNS TABLE ("Id" uuid, "TenantId" uuid, "CompanyId" uuid)
                LANGUAGE sql
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
                AS $$
                    UPDATE einvoice.submissions AS s
                    SET "LeasedUntil" = now() + make_interval(secs => lease_seconds)
                    WHERE s."Id" IN (
                        SELECT d."Id" FROM einvoice.submissions AS d
                        WHERE d."NextAttemptAt" <= now()
                          AND (d."LeasedUntil" IS NULL OR d."LeasedUntil" < now())
                        ORDER BY d."NextAttemptAt"
                        LIMIT batch_size
                        FOR UPDATE SKIP LOCKED)
                    RETURNING s."Id", s."TenantId", s."CompanyId";
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION einvoice.claim_due_submissions(integer, integer);");

            migrationBuilder.DropTable(
                name: "submissions",
                schema: "einvoice");
        }
    }
}
