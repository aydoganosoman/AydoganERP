using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    /// <summary>Every shared table is company-owned data, so each one gets the company isolation policy.</summary>
    public partial class AddSharedRls : Migration
    {
        private static readonly string[] Tables = { "categories", "folders", "groups", "tag_groups", "tags" };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
            {
                migrationBuilder.EnableCompanyRls("shared", table);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
            {
                migrationBuilder.Sql($"""DROP POLICY IF EXISTS tenant_isolation_policy ON "shared"."{table}";""");
                migrationBuilder.Sql($"""ALTER TABLE "shared"."{table}" NO FORCE ROW LEVEL SECURITY;""");
                migrationBuilder.Sql($"""ALTER TABLE "shared"."{table}" DISABLE ROW LEVEL SECURITY;""");
            }
        }
    }
}
