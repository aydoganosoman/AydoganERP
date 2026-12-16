using Microsoft.EntityFrameworkCore.Migrations;

namespace BuildingBlocks.Infrastructure.Data;

public static class TenantRlsMigrationExtensions
{
    private const string TenantCheck = "\"TenantId\" = NULLIF(current_setting('app.current_tenant_id', true), '')::uuid";
    private const string CompanyCheck = "\"CompanyId\" = NULLIF(current_setting('app.current_company_id', true), '')::uuid";

    /// <summary>Isolates a table with a "TenantId" column by tenant.</summary>
    public static void EnableTenantRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, TenantCheck);

    /// <summary>Isolates a table with "TenantId" and "CompanyId" columns by company inside the tenant.</summary>
    public static void EnableCompanyRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck}");

    private static void EnableRls(MigrationBuilder migrationBuilder, string schema, string table, string check)
    {
        var name = $"\"{schema}\".\"{table}\"";

        migrationBuilder.Sql($"ALTER TABLE {name} ENABLE ROW LEVEL SECURITY;");
        migrationBuilder.Sql($"ALTER TABLE {name} FORCE ROW LEVEL SECURITY;");
        migrationBuilder.Sql($"CREATE POLICY tenant_isolation_policy ON {name} FOR ALL USING ({check}) WITH CHECK ({check});");
    }
}
