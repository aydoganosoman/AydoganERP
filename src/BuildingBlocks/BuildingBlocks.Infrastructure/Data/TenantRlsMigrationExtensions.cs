using Microsoft.EntityFrameworkCore.Migrations;

namespace BuildingBlocks.Infrastructure.Data;

public static class TenantRlsMigrationExtensions
{
    private const string TenantCheck = "\"TenantId\" = NULLIF(current_setting('app.current_tenant_id', true), '')::uuid";
    private const string CompanyCheck = "\"CompanyId\" = NULLIF(current_setting('app.current_company_id', true), '')::uuid";
    private const string BranchCheck =
        "(current_setting('app.current_branch_scope', true) = 'all' OR \"BranchId\" = NULLIF(current_setting('app.current_branch_id', true), '')::uuid)";
    private const string OptionalBranchCheck =
        "(current_setting('app.current_branch_scope', true) = 'all' OR \"BranchId\" IS NULL OR \"BranchId\" = NULLIF(current_setting('app.current_branch_id', true), '')::uuid)";
    private const string CrossBranchCheck =
        "(current_setting('app.current_branch_scope', true) = 'all' OR \"BranchId\" = NULLIF(current_setting('app.current_branch_id', true), '')::uuid OR \"TargetBranchId\" = NULLIF(current_setting('app.current_branch_id', true), '')::uuid)";

    /// <summary>Isolates a table with a "TenantId" column by tenant.</summary>
    public static void EnableTenantRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, TenantCheck);

    /// <summary>Isolates a table with "TenantId" and "CompanyId" columns by company inside the tenant.</summary>
    public static void EnableCompanyRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck}");

    /// <summary>Isolates a table strictly by tenant, company, and branch (or all-branches scope).</summary>
    public static void EnableBranchRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck} AND {BranchCheck}");

    /// <summary>Isolates a table by tenant, company, and branch while keeping NULL-branch shared records visible.</summary>
    public static void EnableOptionalBranchRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck} AND {OptionalBranchCheck}");

    /// <summary>Isolates a table spanning two branches (source BranchId and optional TargetBranchId).</summary>
    public static void EnableCrossBranchRls(this MigrationBuilder migrationBuilder, string schema, string table) =>
        EnableRls(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck} AND {CrossBranchCheck}");

    /// <summary>Replaces an existing tenant_isolation_policy with strict branch isolation.</summary>
    public static void ReplaceRlsPolicyWithBranch(this MigrationBuilder migrationBuilder, string schema, string table) =>
        ReplaceRlsPolicy(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck} AND {BranchCheck}");

    /// <summary>Replaces an existing tenant_isolation_policy with optional branch isolation (NULL = company shared).</summary>
    public static void ReplaceRlsPolicyWithOptionalBranch(this MigrationBuilder migrationBuilder, string schema, string table) =>
        ReplaceRlsPolicy(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck} AND {OptionalBranchCheck}");

    /// <summary>Replaces an existing tenant_isolation_policy with cross-branch isolation (BranchId or TargetBranchId).</summary>
    public static void ReplaceRlsPolicyWithCrossBranch(this MigrationBuilder migrationBuilder, string schema, string table) =>
        ReplaceRlsPolicy(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck} AND {CrossBranchCheck}");

    /// <summary>Restores a company-level RLS policy (used in migration Down methods).</summary>
    public static void ReplaceRlsPolicyWithCompany(this MigrationBuilder migrationBuilder, string schema, string table) =>
        ReplaceRlsPolicy(migrationBuilder, schema, table, $"{TenantCheck} AND {CompanyCheck}");

    private static void EnableRls(MigrationBuilder migrationBuilder, string schema, string table, string check)
    {
        var name = $"\"{schema}\".\"{table}\"";

        migrationBuilder.Sql($"ALTER TABLE {name} ENABLE ROW LEVEL SECURITY;");
        migrationBuilder.Sql($"ALTER TABLE {name} FORCE ROW LEVEL SECURITY;");
        migrationBuilder.Sql($"CREATE POLICY tenant_isolation_policy ON {name} FOR ALL USING ({check}) WITH CHECK ({check});");
    }

    private static void ReplaceRlsPolicy(MigrationBuilder migrationBuilder, string schema, string table, string check)
    {
        var name = $"\"{schema}\".\"{table}\"";

        migrationBuilder.Sql($"DROP POLICY IF EXISTS tenant_isolation_policy ON {name};");
        migrationBuilder.Sql($"CREATE POLICY tenant_isolation_policy ON {name} FOR ALL USING ({check}) WITH CHECK ({check});");
    }
}
